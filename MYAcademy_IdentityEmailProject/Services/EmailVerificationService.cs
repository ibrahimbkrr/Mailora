using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using MYAcademy_IdentityEmailProject.Context;
using System.Data.Common;
using Microsoft.Extensions.Options;
using MYAcademy_IdentityEmailProject.Entities;
using MYAcademy_IdentityEmailProject.Enums;
using MYAcademy_IdentityEmailProject.Settings;
using System.Security.Cryptography;
using System.Text;
using System.Globalization;
using System.Text.RegularExpressions;

namespace MYAcademy_IdentityEmailProject.Services
{
    public class EmailVerificationService
        : IEmailVerificationService
    {
        private readonly UserManager<AppUser> _userManager;
        private readonly EmailContext _db;

        private readonly EmailVerificationSettings _settings;

        private readonly ILogger<EmailVerificationService> _logger;

        private readonly byte[] _secretKey;


        // ==========================================
        // CONSTRUCTOR
        // ==========================================

        public EmailVerificationService(
            UserManager<AppUser> userManager,
            EmailContext db,
            IOptions<EmailVerificationSettings> options,
            ILogger<EmailVerificationService> logger)
        {
            _userManager = userManager;
            _db = db;
            _settings = options.Value;
            _logger = logger;

            if (_settings.CodeExpirationMinutes <= 0 ||
                _settings.MaxFailedAttempts <= 0 ||
                _settings.ResendCooldownSeconds <= 0)
            {
                throw new InvalidOperationException(
                    "E-posta doğrulama ayarları geçersiz.");
            }

            _secretKey = GetSecretKey();
        }


        // ==========================================
        // GİZLİ ANAHTARI OKUMA
        // ==========================================

        // Both verification and resend lock the same SQL Server row until commit.
        // UserManager retains Identity validation and concurrency-stamp updates.
        private async Task<bool> LockAndReloadAsync(AppUser user)
        {
            var current = await _db.Users.FromSqlInterpolated(
                $"SELECT * FROM [AspNetUsers] WITH (UPDLOCK, ROWLOCK) WHERE [Id] = {user.Id}")
                .AsNoTracking().SingleOrDefaultAsync();
            if (current == null) return false;
            await _db.Entry(user).ReloadAsync();
            return true;
        }

        public async Task<bool> SaveVerificationCodeAsync(AppUser user, string code)
        {
            try
            {
                await using var transaction = await _db.Database.BeginTransactionAsync();
                if (!await LockAndReloadAsync(user)) return false;
                var saved = await SaveVerificationCodeCoreAsync(user, code);
                if (saved) await transaction.CommitAsync();
                return saved;
            }
            catch (Exception ex) when (ex is DbException or DbUpdateException)
            {
                _logger.LogWarning("Doğrulama kodu güncellemesi tamamlanamadı.");
                return false;
            }
        }

        public async Task<EmailVerificationResult> VerifyCodeAsync(AppUser user, string code)
        {
            var expectedHash = user.ValidCodeHash;
            var expectedSentDate = user.ValidCodeLastSentDate;
            try
            {
                await using var transaction = await _db.Database.BeginTransactionAsync();
                if (!await LockAndReloadAsync(user)) return EmailVerificationResult.UpdateFailed;
                if (user.EmailConfirmed) return EmailVerificationResult.AlreadyConfirmed;
                // Do not apply an old request to a newly issued code, even if digits repeat.
                if (user.ValidCodeHash != expectedHash || user.ValidCodeLastSentDate != expectedSentDate)
                    return EmailVerificationResult.UpdateFailed;
                var result = await VerifyCodeCoreAsync(user, code);
                if (result != EmailVerificationResult.UpdateFailed) await transaction.CommitAsync();
                return result;
            }
            catch (Exception ex) when (ex is DbException or DbUpdateException)
            {
                _logger.LogWarning("Doğrulama işlemi tamamlanamadı.");
                return EmailVerificationResult.UpdateFailed;
            }
        }

        private byte[] GetSecretKey()
        {
            if (string.IsNullOrWhiteSpace(
                _settings.SecretKey))
            {
                throw new InvalidOperationException(
                    "E-posta doğrulama gizli anahtarı bulunamadı.");
            }

            byte[] key;

            try
            {
                key = Convert.FromBase64String(
                    _settings.SecretKey);
            }
            catch (FormatException ex)
            {
                throw new InvalidOperationException(
                    "E-posta doğrulama gizli anahtarı " +
                    "geçerli Base64 formatında değil.",
                    ex);
            }

            if (key.Length != 32)
            {
                throw new InvalidOperationException(
                    "E-posta doğrulama gizli anahtarı " +
                    "32 byte uzunluğunda olmalıdır.");
            }

            return key;
        }


        // ==========================================
        // GÜVENLİ DOĞRULAMA KODU ÜRETME
        // ==========================================

        public string GenerateCode()
        {
            return RandomNumberGenerator
                .GetInt32(100000, 1000000)
                .ToString(CultureInfo.InvariantCulture);
        }


        // ==========================================
        // HMAC-SHA256 HESAPLAMA
        // ==========================================

        private string ComputeCodeHash(
            string userId,
            string code)
        {
            string data =
                $"Mailora:EmailVerification:{userId}:{code}";

            byte[] dataBytes =
                Encoding.UTF8.GetBytes(data);

            byte[] hashBytes =
                HMACSHA256.HashData(
                    _secretKey,
                    dataBytes);

            return Convert.ToHexString(hashBytes);
        }


        // ==========================================
        // HMAC DEĞERLERİNİ GÜVENLİ KARŞILAŞTIRMA
        // ==========================================

        private bool IsCodeHashValid(
            AppUser user,
            string code)
        {
            if (string.IsNullOrWhiteSpace(code) ||
                !Regex.IsMatch(code, @"\A[0-9]{6}\z"))
            {
                return false;
            }

            if (string.IsNullOrWhiteSpace(
                    user.ValidCodeHash) ||
                user.ValidCodeHash.Length != 64)
            {
                return false;
            }

            string computedHash = ComputeCodeHash(
                user.Id,
                code);

            try
            {
                byte[] storedHashBytes =
                    Convert.FromHexString(
                        user.ValidCodeHash);

                byte[] computedHashBytes =
                    Convert.FromHexString(
                        computedHash);

                return CryptographicOperations.FixedTimeEquals(
                    storedHashBytes,
                    computedHashBytes);
            }
            catch (FormatException)
            {
                _logger.LogWarning(
                    "Geçersiz doğrulama hash formatı. " +
                    "UserId: {UserId}",
                    user.Id);

                return false;
            }
        }


        // ==========================================
        // YENİDEN GÖNDERİM İÇİN KALAN SÜRE
        // ==========================================

        public int GetRemainingResendSeconds(AppUser user)
        {
            if (user.ValidCodeLastSentDate == null)
            {
                return 0;
            }

            var nextAllowedDate =
                user.ValidCodeLastSentDate.Value
                    .AddSeconds(
                        _settings.ResendCooldownSeconds);

            var remainingSeconds =
                (nextAllowedDate - DateTime.UtcNow)
                    .TotalSeconds;

            return Math.Max(
                0,
                (int)Math.Ceiling(remainingSeconds));
        }


        // ==========================================
        // YENİDEN KOD GÖNDERME KONTROLÜ
        // ==========================================

        public bool CanResendCode(AppUser user)
        {
            if (user.EmailConfirmed)
            {
                return false;
            }

            return GetRemainingResendSeconds(user) == 0;
        }


        // ==========================================
        // DOĞRULAMA KODUNU KAYDETME
        // ==========================================

        private async Task<bool> SaveVerificationCodeCoreAsync(
            AppUser user,
            string code)
        {
            // 1. Kod formatını kontrol et
            if (string.IsNullOrWhiteSpace(code) ||
                !Regex.IsMatch(code, @"\A[0-9]{6}\z"))
            {
                return false;
            }

            // 2. Yeni kod oluşturma iznini kontrol et
            if (!CanResendCode(user))
            {
                return false;
            }

            // 3. Mevcut UTC zamanını al
            var now = DateTime.UtcNow;

            // 4. HMAC değerini oluştur
            user.ValidCodeHash = ComputeCodeHash(
                user.Id,
                code);

            // 5. Kodun geçerlilik süresini belirle
            user.ValidCodeExpireDate =
                now.AddMinutes(
                    _settings.CodeExpirationMinutes);

            // 6. Yanlış deneme sayısını sıfırla
            user.ValidCodeFailedAttempts = 0;

            // 7. Son kod oluşturma zamanını kaydet
            user.ValidCodeLastSentDate = now;

            // 8. Eski açık doğrulama kodunu temizle
            user.ValidCode = null;

            // 9. Kullanıcı bilgilerini güncelle
            var result = await _userManager.UpdateAsync(user);

            // 10. Güncelleme sonucunu kontrol et
            if (!result.Succeeded)
            {
                _logger.LogWarning(
                    "Doğrulama kodu kaydedilemedi. " +
                    "UserId: {UserId}, ErrorCodes: {ErrorCodes}",
                    user.Id,
                    string.Join(", ",
                        result.Errors.Select(x => x.Code)));

                return false;
            }

            return true;
        }


        // ==========================================
        // DOĞRULAMA KODUNU KONTROL ETME
        // ==========================================

        private async Task<EmailVerificationResult> VerifyCodeCoreAsync(
            AppUser user,
            string code)
        {
            // 1. Hesap daha önce doğrulanmış mı?
            if (user.EmailConfirmed)
            {
                return EmailVerificationResult.AlreadyConfirmed;
            }

            // 2. Maksimum deneme hakkı dolmuş mu?
            if (user.ValidCodeFailedAttempts >=
                _settings.MaxFailedAttempts)
            {
                return EmailVerificationResult.MaxAttemptsExceeded;
            }

            // 3. Aktif doğrulama kodu var mı?
            if (string.IsNullOrWhiteSpace(user.ValidCodeHash) ||
                user.ValidCodeExpireDate == null)
            {
                return EmailVerificationResult.CodeNotFound;
            }

            // 4. Kodun geçerlilik süresi dolmuş mu?
            if (user.ValidCodeExpireDate.Value <= DateTime.UtcNow)
            {
                return EmailVerificationResult.ExpiredCode;
            }

            // 5. Girilen doğrulama kodunu kontrol et
            if (!IsCodeHashValid(user, code))
            {
                // Yanlış deneme sayısını artır
                user.ValidCodeFailedAttempts++;

                bool maxAttemptsExceeded =
                    user.ValidCodeFailedAttempts >=
                    _settings.MaxFailedAttempts;

                // Deneme hakkı dolduysa kodu geçersiz kıl
                if (maxAttemptsExceeded)
                {
                    user.ValidCodeHash = null;

                    user.ValidCodeExpireDate = null;

                    user.ValidCode = null;
                }

                // Yanlış denemeyi veritabanına kaydet
                var updateResult =
                    await _userManager.UpdateAsync(user);

                if (!updateResult.Succeeded)
                {
                    _logger.LogWarning(
                        "Doğrulama denemesi kaydedilemedi. " +
                        "UserId: {UserId}, ErrorCodes: {ErrorCodes}",
                        user.Id,
                        string.Join(", ",
                            updateResult.Errors.Select(x => x.Code)));

                    return EmailVerificationResult.UpdateFailed;
                }

                return maxAttemptsExceeded
                    ? EmailVerificationResult.MaxAttemptsExceeded
                    : EmailVerificationResult.InvalidCode;
            }

            // 6. Hesabı doğrula
            user.EmailConfirmed = true;

            // 7. Doğrulama bilgilerini temizle
            user.ValidCodeHash = null;

            user.ValidCodeExpireDate = null;

            user.ValidCodeFailedAttempts = 0;

            user.ValidCodeLastSentDate = null;

            user.ValidCode = null;

            // 8. Kullanıcı bilgilerini veritabanına kaydet
            var result = await _userManager.UpdateAsync(user);

            // 9. Güncelleme sonucunu kontrol et
            if (!result.Succeeded)
            {
                _logger.LogWarning(
                    "E-posta doğrulaması kaydedilemedi. " +
                    "UserId: {UserId}, ErrorCodes: {ErrorCodes}",
                    user.Id,
                    string.Join(", ",
                        result.Errors.Select(x => x.Code)));

                return EmailVerificationResult.UpdateFailed;
            }

            // 10. Hesap başarıyla doğrulandı
            return EmailVerificationResult.Success;
        }
    }
}