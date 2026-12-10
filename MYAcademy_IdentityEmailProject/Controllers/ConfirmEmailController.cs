using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using MYAcademy_IdentityEmailProject.Entities;
using MYAcademy_IdentityEmailProject.Enums;
using MYAcademy_IdentityEmailProject.Models;
using MYAcademy_IdentityEmailProject.Services;
using MYAcademy_IdentityEmailProject.Settings;
using Microsoft.AspNetCore.RateLimiting;

namespace MYAcademy_IdentityEmailProject.Controllers
{
    [AllowAnonymous]
    [ResponseCache(
        Duration = 0,
        Location = ResponseCacheLocation.None,
        NoStore = true)]
    public class ConfirmEmailController : Controller
    {
        private readonly UserManager<AppUser> _userManager;
        private readonly IEmailVerificationService _emailVerificationService;
        private readonly IEmailService _emailService;
        private readonly EmailVerificationSettings _verificationSettings;
        private readonly ILogger<ConfirmEmailController> _logger;

        public ConfirmEmailController(
            UserManager<AppUser> userManager,
            IEmailVerificationService emailVerificationService,
            IEmailService emailService,
            IOptions<EmailVerificationSettings> verificationOptions,
            ILogger<ConfirmEmailController> logger)
        {
            _userManager = userManager;
            _emailVerificationService = emailVerificationService;
            _emailService = emailService;
            _verificationSettings = verificationOptions.Value;
            _logger = logger;
        }


        // ==========================================
        // DOĞRULAMA EKRANI
        // ==========================================

        [HttpGet]
        public async Task<IActionResult> ConfirmEmail()
        {
            var email =
                TempData.Peek("VerificationEmail") as string;

            var model = new ConfirmEmailViewModel
            {
                Email = email ?? string.Empty
            };

            await PopulateTimersAsync(model);

            return View(model);
        }


        // ==========================================
        // DOĞRULAMA İŞLEMİ
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting("VerifyEmailPolicy")]
        public async Task<IActionResult> ConfirmEmail(
            ConfirmEmailViewModel model)
        {
            if (!ModelState.IsValid)
            {
                model.ConfirmCode = string.Empty;

                await PopulateTimersAsync(model);

                return View(model);
            }

            var user = await _userManager.FindByEmailAsync(
                model.Email.Trim());

            if (user == null)
            {
                ModelState.AddModelError(
                    "",
                    "Hesap doğrulanamadı. Bilgilerinizi kontrol ediniz.");

                model.ConfirmCode = string.Empty;

                ModelState.Remove(nameof(model.ConfirmCode));

                await PopulateTimersAsync(model);

                return View(model);
            }

            var result =
                await _emailVerificationService.VerifyCodeAsync(
                    user,
                    model.ConfirmCode);

            if (result == EmailVerificationResult.Success)
            {
                TempData.Remove("VerificationEmail");
                TempData.Remove("VerificationUserId");

                TempData["ConfirmEmailSuccess"] =
                    "E-posta adresiniz başarıyla doğrulandı. " +
                    "Artık hesabınıza giriş yapabilirsiniz.";

                return RedirectToAction("SignIn", "Login");
            }

            ModelState.AddModelError(
                "",
                "Hesap doğrulanamadı. Bilgilerinizi kontrol ediniz.");

            model.ConfirmCode = string.Empty;

            ModelState.Remove(nameof(model.ConfirmCode));

            // Güncelleme başarısızsa mevcut kullanıcı
            // nesnesindeki sayaç bilgilerine güvenme.
            if (result == EmailVerificationResult.UpdateFailed)
            {
                ResetTimers(model);
            }
            else
            {
                await PopulateTimersAsync(model);
            }

            return View(model);
        }


        // ==========================================
        // YENİDEN DOĞRULAMA KODU GÖNDERME
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting("ResendCodePolicy")]
        public async Task<IActionResult> ResendVerificationCode(
            ResendVerificationCodeViewModel model)
        {
            if (!ModelState.IsValid)
            {
                TempData["VerificationWarning"] =
                    "Lütfen geçerli bir e-posta adresi giriniz.";

                return RedirectToAction(nameof(ConfirmEmail));
            }

            string email = model.Email.Trim();

            TempData["VerificationEmail"] = email;

            const string responseMessage =
                "E-posta adresiniz doğrulanmaya uygunsa " +
                "ve yeniden gönderim süresi dolmuşsa " +
                "yeni bir doğrulama kodu gönderilecektir.";

            TempData["VerificationInfo"] = responseMessage;

            var user = await _userManager.FindByEmailAsync(email);

            if (user == null || user.EmailConfirmed)
            {
                return RedirectToAction(nameof(ConfirmEmail));
            }

            if (!_emailVerificationService.CanResendCode(user))
            {
                return RedirectToAction(nameof(ConfirmEmail));
            }

            string validCode =
                _emailVerificationService.GenerateCode();

            bool isCodeSaved =
                await _emailVerificationService
                    .SaveVerificationCodeAsync(
                        user,
                        validCode);

            if (!isCodeSaved)
            {
                _logger.LogWarning(
                    "Yeni doğrulama kodu kaydedilemedi. " +
                    "UserId: {UserId}",
                    user.Id);

                return RedirectToAction(nameof(ConfirmEmail));
            }

            string subject =
                "Mailora - Yeni Doğrulama Kodu";

            string body =
                $"Merhaba {user.Name},\n\n" +

                "Yeni doğrulama kodunuz:\n\n" +

                $"{validCode}\n\n" +

                $"Doğrulama kodunuz " +
                $"{_verificationSettings.CodeExpirationMinutes} " +
                "dakika geçerlidir.\n\n" +

                "Önceki doğrulama isteğinizin yerine " +
                "bu e-postadaki kodu kullanınız.\n\n" +

                "Güvenliğiniz için doğrulama kodunuzu " +
                "kimseyle paylaşmayınız.\n\n" +

                "Mailora Ekibi";

            try
            {
                await _emailService.SendEmailAsync(
                    user.Email!,
                    subject,
                    body);
            }
            catch (Exception)
            {
                _logger.LogError(
                    "Yeni doğrulama e-postası gönderilemedi. " +
                    "UserId: {UserId}",
                    user.Id);
            }

            return RedirectToAction(nameof(ConfirmEmail));
        }


        // ==========================================
        // GERÇEK SAYAÇ BİLGİLERİNİ HAZIRLA
        // ==========================================

        private async Task PopulateTimersAsync(
            ConfirmEmailViewModel model)
        {
            // Form üzerinden gönderilebilecek sayaç
            // değerlerine güvenmiyoruz.
            ResetTimers(model);

            var verificationUserId =
    TempData.Peek("VerificationUserId")?.ToString();

            if (string.IsNullOrWhiteSpace(verificationUserId))
            {
                return;
            }

            var user = await _userManager.FindByIdAsync(
                verificationUserId);

            if (user == null || user.EmailConfirmed)
            {
                TempData.Remove("VerificationUserId");

                return;
            }

            // E-posta adresi kayıt akışındaki
            // kullanıcıya ait olmalı.
            if (!string.Equals(
                    _userManager.NormalizeEmail(model.Email?.Trim()),
                    user.NormalizedEmail,
                    StringComparison.Ordinal))
            {
                return;
            }

            model.CodeLifetimeSeconds =
                _verificationSettings.CodeExpirationMinutes * 60;

            // Kodun geçerlilik süresi
            if (user.ValidCodeExpireDate.HasValue &&
                !string.IsNullOrWhiteSpace(user.ValidCodeHash))
            {
                model.CodeExpiresAt =
                    ToUnixMilliseconds(
                        user.ValidCodeExpireDate.Value);
            }

            // Yeniden kod gönderilebilecek zaman
            if (user.ValidCodeLastSentDate.HasValue)
            {
                var resendAvailableDate =
                    user.ValidCodeLastSentDate.Value
                        .AddSeconds(
                            _verificationSettings.ResendCooldownSeconds);

                model.ResendAvailableAt =
                    ToUnixMilliseconds(resendAvailableDate);
            }

            model.ShowTimers =
                model.CodeExpiresAt.HasValue ||
                model.ResendAvailableAt.HasValue;
        }


        // ==========================================
        // SAYAÇ BİLGİLERİNİ SIFIRLA
        // ==========================================

        private static void ResetTimers(
            ConfirmEmailViewModel model)
        {
            model.ShowTimers = false;
            model.CodeExpiresAt = null;
            model.ResendAvailableAt = null;
            model.CodeLifetimeSeconds = 0;
        }


        // ==========================================
        // UTC TARİHİ UNIX TIMESTAMP'E DÖNÜŞTÜR
        // ==========================================

        private static long ToUnixMilliseconds(DateTime date)
        {
            var utcDate = DateTime.SpecifyKind(
                date,
                DateTimeKind.Utc);

            return new DateTimeOffset(utcDate)
                .ToUnixTimeMilliseconds();
        }
    }
}