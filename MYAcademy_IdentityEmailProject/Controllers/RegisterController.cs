using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using MYAcademy_IdentityEmailProject.Entities;
using MYAcademy_IdentityEmailProject.Models;
using MYAcademy_IdentityEmailProject.Services;
using MYAcademy_IdentityEmailProject.Settings;
using Microsoft.AspNetCore.RateLimiting;

namespace MYAcademy_IdentityEmailProject.Controllers
{
    [AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public class RegisterController : Controller
    {
        private readonly UserManager<AppUser> _userManager;

        private readonly IEmailService _emailService;

        private readonly IEmailVerificationService
            _emailVerificationService;

        private readonly EmailVerificationSettings
            _verificationSettings;

        private readonly ILogger<RegisterController> _logger;


        // ==========================================
        // CONSTRUCTOR
        // ==========================================

        public RegisterController(
            UserManager<AppUser> userManager,
            IEmailService emailService,
            IEmailVerificationService emailVerificationService,
            IOptions<EmailVerificationSettings> verificationOptions,
            ILogger<RegisterController> logger)
        {
            _userManager = userManager;

            _emailService = emailService;

            _emailVerificationService =
                emailVerificationService;

            _verificationSettings =
                verificationOptions.Value;

            _logger = logger;
        }


        // ==========================================
        // KAYIT EKRANI
        // ==========================================

        [HttpGet]
        public IActionResult SignUp()
        {
            return View(new UserRegisterViewModel());
        }


        // ==========================================
        // KAYIT İŞLEMİ
        // ==========================================

        [HttpPost]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting("RegisterPolicy")]
        public async Task<IActionResult> SignUp(
            UserRegisterViewModel _userRegisterViewModel)
        {
            // 1. Model doğrulaması
            if (!ModelState.IsValid)
            {
                return View(_userRegisterViewModel);
            }


            // 2. Kullanıcı nesnesini oluştur
            AppUser appUser = new AppUser
            {
                Name = _userRegisterViewModel.Name.Trim(),

                Surname =
                    _userRegisterViewModel.Surname.Trim(),

                Email =
                    _userRegisterViewModel.Email.Trim(),

                UserName =
                    _userRegisterViewModel.Username.Trim(),

                EmailConfirmed = false
            };


            // 3. Kullanıcıyı Identity ile kaydet
            var result = await _userManager.CreateAsync(
                appUser,
                _userRegisterViewModel.Password);


            // 4. Kullanıcı oluşturulamadıysa
            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(
                        "",
                        error.Description);
                }

                return View(_userRegisterViewModel);
            }


            // 5. E-posta adresini doğrulama ekranına aktar
            TempData["VerificationEmail"] =
                appUser.Email;


            // 6. Güvenli doğrulama kodu oluştur
            string validCode =
                _emailVerificationService.GenerateCode();


            // 7. Doğrulama kodunun HMAC değerini kaydet
            bool isCodeSaved =
                await _emailVerificationService
                    .SaveVerificationCodeAsync(
                        appUser,
                        validCode);


            // 8. Kod kaydedilemediyse e-posta gönderme
            if (!isCodeSaved)
            {
                _logger.LogWarning(
                    "Kullanıcı oluşturuldu ancak doğrulama " +
                    "kodu kaydedilemedi. UserId: {UserId}",
                    appUser.Id);

                TempData["VerificationWarning"] =
                    "Hesabınız oluşturuldu ancak doğrulama " +
                    "kodu hazırlanamadı. Yeni bir kod istemeniz gerekiyor.";

                return RedirectToAction(
                    "ConfirmEmail",
                    "ConfirmEmail");
            }


            // 9. Doğrulama e-postasını hazırla
            string subject =
                "Mailora - E-posta Doğrulama";

            string body =
                $"Merhaba {appUser.Name},\n\n" +

                "Mailora'ya hoş geldiniz!\n\n" +

                "Hesabınızı aktifleştirmek için " +
                "doğrulama kodunuz:\n\n" +

                $"{validCode}\n\n" +

                $"Doğrulama kodunuz " +
                $"{_verificationSettings.CodeExpirationMinutes} " +
                "dakika geçerlidir.\n\n" +

                "Güvenliğiniz için doğrulama kodunuzu " +
                "kimseyle paylaşmayınız.\n\n" +

                "Mailora Ekibi";


            // 10. Doğrulama kodunu e-posta ile gönder
            try
            {
                await _emailService.SendEmailAsync(
                    appUser.Email!,
                    subject,
                    body);
            }
            catch (Exception)
            {
                _logger.LogError(
                    "Doğrulama e-postası gönderilemedi. " +
                    "UserId: {UserId}",
                    appUser.Id);

                TempData["VerificationWarning"] =
                    "Hesabınız oluşturuldu ancak doğrulama " +
                    "e-postasının gönderimi tamamlanamadı.";

                return RedirectToAction(
                    "ConfirmEmail",
                    "ConfirmEmail");
            }


            // 11. Başarı mesajını hazırla
            TempData["VerificationSuccess"] =
                "Hesabınız oluşturuldu. E-posta adresinize " +
                "6 haneli doğrulama kodu gönderildi.";

            TempData["VerificationUserId"] = appUser.Id.ToString();


            // 12. Doğrulama ekranına yönlendir
            return RedirectToAction(
                "ConfirmEmail",
                "ConfirmEmail");
        }
    }
}