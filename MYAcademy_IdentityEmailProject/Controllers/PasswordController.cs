using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;
using MYAcademy_IdentityEmailProject.Entities;
using MYAcademy_IdentityEmailProject.Models;
using MYAcademy_IdentityEmailProject.Services;
using MYAcademy_IdentityEmailProject.Settings;
using System.Text;

namespace MYAcademy_IdentityEmailProject.Controllers
{
    [Authorize]
    [ResponseCache(
        Duration = 0,
        Location = ResponseCacheLocation.None,
        NoStore = true)]
    public class PasswordController : Controller
    {
        private readonly UserManager<AppUser> _userManager;
        private readonly SignInManager<AppUser> _signInManager;
        private readonly IEmailService _emailService;
        private readonly PasswordResetSettings _passwordResetSettings;
        private readonly ILogger<PasswordController> _logger;


        // ==========================================
        // CONSTRUCTOR
        // ==========================================

        public PasswordController(
            UserManager<AppUser> userManager,
            SignInManager<AppUser> signInManager,
            IEmailService emailService,
            IOptions<PasswordResetSettings> passwordResetOptions,
            ILogger<PasswordController> logger)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _emailService = emailService;
            _passwordResetSettings = passwordResetOptions.Value;
            _logger = logger;
        }


        // ==========================================
        // ŞİFREMİ UNUTTUM EKRANI
        // ==========================================
        [AllowAnonymous]
        [HttpGet]
        public IActionResult ForgotPassword()
        {
            return View(new ForgotPasswordViewModel());
        }


        // ==========================================
        // ŞİFRE SIFIRLAMA TALEBİ
        // ==========================================

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting("ForgotPasswordPolicy")]
        public async Task<IActionResult> ForgotPassword(
            ForgotPasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }


            // 1. Kullanıcıyı bul

            var user = await _userManager.FindByEmailAsync(
                model.Email.Trim());


            // 2. Kullanıcı ve e-posta doğrulama kontrolü

            if (user == null || !user.EmailConfirmed)
            {
                return RedirectToAction(
                    nameof(ForgotPasswordConfirmation));
            }


            // 3. Uygulama adresini kontrol et

            if (!Uri.TryCreate(
                    _passwordResetSettings.BaseUrl,
                    UriKind.Absolute,
                    out var baseUri)
                || baseUri.Scheme != Uri.UriSchemeHttps
                || !string.IsNullOrEmpty(baseUri.UserInfo)
                || !string.IsNullOrEmpty(baseUri.Query)
                || !string.IsNullOrEmpty(baseUri.Fragment))
            {
                _logger.LogError(
                    "Şifre sıfırlama uygulama adresi geçersiz.");

                return RedirectToAction(
                    nameof(ForgotPasswordConfirmation));
            }


            // 4. Identity token oluştur

            string token =
                await _userManager
                    .GeneratePasswordResetTokenAsync(user);


            // 5. Token'ı URL uyumlu hale getir

            string encodedToken =
                WebEncoders.Base64UrlEncode(
                    Encoding.UTF8.GetBytes(token));


            // 6. Şifre sıfırlama bağlantısını oluştur

            string resetPath =
                Url.Action(
                    nameof(ResetPassword),
                    "Password")
                ?? throw new InvalidOperationException(
                    "Şifre sıfırlama adresi oluşturulamadı.");

            string resetUrl =
                QueryHelpers.AddQueryString(
                    new Uri(baseUri, resetPath).AbsoluteUri,
                    new Dictionary<string, string?>
                    {
                        ["userId"] = user.Id.ToString(),
                        ["token"] = encodedToken
                    });


            // 7. E-posta içeriğini hazırla

            string subject =
                "Mailora - Şifre Sıfırlama";

            string body =
                $"Merhaba {user.Name},\n\n" +

                "Mailora hesabınız için bir şifre " +
                "sıfırlama talebi oluşturuldu.\n\n" +

                "Yeni şifrenizi belirlemek için " +
                "aşağıdaki bağlantıyı kullanabilirsiniz:\n\n" +

                $"{resetUrl}\n\n" +

                "Bu bağlantı 30 dakika geçerlidir.\n\n" +

                "Bu işlemi siz gerçekleştirmediyseniz " +
                "e-postayı dikkate almayınız.\n\n" +

                "Mailora Ekibi";


            // 8. E-postayı gönder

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
                    "Şifre sıfırlama e-postası gönderilemedi. " +
                    "UserId: {UserId}",
                    user.Id);
            }


            // 9. Bilgilendirme ekranına yönlendir

            return RedirectToAction(
                nameof(ForgotPasswordConfirmation));
        }


        // ==========================================
        // ŞİFRE SIFIRLAMA TALEBİ BİLGİLENDİRMESİ
        // ==========================================

        [AllowAnonymous]
        [HttpGet]
        public IActionResult ForgotPasswordConfirmation()
        {
            return View();
        }


        // ==========================================
        // YENİ ŞİFRE BELİRLEME EKRANI
        // ==========================================

        [AllowAnonymous]
        [HttpGet]
        public async Task<IActionResult> ResetPassword(
            string? userId,
            string? token)
        {
            SetResetSecurityHeaders();


            // 1. Bağlantı parametrelerini kontrol et

            if (string.IsNullOrWhiteSpace(userId) ||
                string.IsNullOrWhiteSpace(token) ||
                token.Length > 4096)
            {
                return View("InvalidResetPassword");
            }


            // 2. Kullanıcıyı bul

            var user =
                await _userManager.FindByIdAsync(userId);

            if (user == null || !user.EmailConfirmed)
            {
                return View("InvalidResetPassword");
            }


            // 3. Token'ı çöz

            string decodedToken;

            try
            {
                decodedToken =
                    Encoding.UTF8.GetString(
                        WebEncoders.Base64UrlDecode(token));
            }
            catch (FormatException)
            {
                return View("InvalidResetPassword");
            }


            // 4. Token geçerliliğini kontrol et

            bool isTokenValid =
                await _userManager.VerifyUserTokenAsync(
                    user,
                    _userManager.Options.Tokens
                        .PasswordResetTokenProvider,
                    UserManager<AppUser>.ResetPasswordTokenPurpose,
                    decodedToken);

            if (!isTokenValid)
            {
                return View("InvalidResetPassword");
            }


            // 5. ViewModel oluştur

            var model = new ResetPasswordViewModel
            {
                UserId = userId,
                Token = token
            };

            return View(model);
        }


        // ==========================================
        // YENİ ŞİFREYİ KAYDET
        // ==========================================

        [AllowAnonymous]
        [HttpPost]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting("ResetPasswordPolicy")]
        public async Task<IActionResult> ResetPassword(
            ResetPasswordViewModel model)
        {
            SetResetSecurityHeaders();


            // 1. Bağlantı bilgilerini kontrol et

            if (string.IsNullOrWhiteSpace(model.UserId) ||
                string.IsNullOrWhiteSpace(model.Token) ||
                model.Token.Length > 4096)
            {
                return View("InvalidResetPassword");
            }


            // 2. Model doğrulaması

            if (!ModelState.IsValid)
            {
                return View(model);
            }


            // 3. Kullanıcıyı bul

            var user = await _userManager.FindByIdAsync(
                model.UserId);

            if (user == null || !user.EmailConfirmed)
            {
                return View("InvalidResetPassword");
            }


            // 4. Token'ı çöz

            string decodedToken;

            try
            {
                decodedToken =
                    Encoding.UTF8.GetString(
                        WebEncoders.Base64UrlDecode(
                            model.Token));
            }
            catch (FormatException)
            {
                return View("InvalidResetPassword");
            }


            // 5. Identity ile şifreyi sıfırla

            var result =
                await _userManager.ResetPasswordAsync(
                    user,
                    decodedToken,
                    model.Password);


            // 6. İşlem başarısızsa

            if (!result.Succeeded)
            {
                if (result.Errors.Any(
                    error => error.Code == "InvalidToken"))
                {
                    return View("InvalidResetPassword");
                }

                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(
                        "",
                        error.Description);
                }

                return View(model);
            }


            // 7. Başarılı işlem

            _logger.LogInformation(
                "Kullanıcı şifresini sıfırladı. UserId: {UserId}",
                user.Id);


            // 8. Başarı ekranına erişim bilgisi oluştur

            TempData["PasswordResetSuccess"] = true;


            // 9. Başarı ekranına yönlendir

            return RedirectToAction(
                nameof(ResetPasswordConfirmation));
        }


        // ==========================================
        // ŞİFRE SIFIRLAMA BAŞARI EKRANI
        // ==========================================

        [AllowAnonymous]
        [HttpGet]
        public IActionResult ResetPasswordConfirmation()
        {
            if (TempData["PasswordResetSuccess"] is not true)
            {
                return RedirectToAction("SignIn", "Login");
            }

            return View();
        }


        // ==========================================
        // ŞİFRE DEĞİŞTİRME EKRANI
        // ==========================================

        [HttpGet]
        public IActionResult ChangePassword()
        {
            return View(new ChangePasswordViewModel());
        }


        // ==========================================
        // ŞİFRE DEĞİŞTİRME İŞLEMİ
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting("ChangePasswordPolicy")]
        public async Task<IActionResult> ChangePassword(
            ChangePasswordViewModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            // 1. Oturum açan kullanıcıyı getir

            var user = await _userManager.GetUserAsync(User);

            if (user == null)
            {
                await _signInManager.SignOutAsync();
                return RedirectToAction("SignIn", "Login");
            }

            // 2. Eski ve yeni şifre aynı mı?

            if (model.CurrentPassword == model.NewPassword)
            {
                ModelState.AddModelError(
                    nameof(model.NewPassword),
                    "Yeni şifreniz mevcut şifrenizden farklı olmalıdır.");

                return View(model);
            }

            // 3. Identity ile şifreyi değiştir

            var result = await _userManager.ChangePasswordAsync(
                user,
                model.CurrentPassword,
                model.NewPassword);

            // 4. İşlem başarısızsa

            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    if (error.Code == "PasswordMismatch")
                    {
                        ModelState.AddModelError(
                            nameof(model.CurrentPassword),
                            "Mevcut şifreniz hatalı.");
                    }
                    else
                    {
                        ModelState.AddModelError("", error.Description);
                    }
                }

                return View(model);
            }

            // 5. Kullanıcının oturumunu güncelle

            await _signInManager.RefreshSignInAsync(user);

            // 6. Başarılı işlem

            _logger.LogInformation(
                "Kullanıcı şifresini değiştirdi. UserId: {UserId}",
                user.Id);

            TempData["ChangePasswordSuccess"] =
                "Şifreniz başarıyla güncellendi.";

            return RedirectToAction(nameof(ChangePassword));
        }


        // ==========================================
        // GÜVENLİK BAŞLIKLARI
        // ==========================================

        private void SetResetSecurityHeaders()
        {
            Response.Headers["Referrer-Policy"] = "no-referrer";

            Response.Headers["X-Robots-Tag"] =
                "noindex, nofollow";

            Response.Headers["Cache-Control"] = "no-store";
        }
    }
}