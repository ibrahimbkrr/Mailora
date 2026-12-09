using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using MYAcademy_IdentityEmailProject.Entities;
using MYAcademy_IdentityEmailProject.Models;

namespace MYAcademy_IdentityEmailProject.Controllers
{
    [AllowAnonymous]
    [ResponseCache(
        Duration = 0,
        Location = ResponseCacheLocation.None,
        NoStore = true)]
    public class LoginController : Controller
    {
        private readonly UserManager<AppUser> _userManager;
        private readonly SignInManager<AppUser> _signInManager;
        private readonly ILogger<LoginController> _logger;


        // CONSTRUCTOR

        public LoginController(
            UserManager<AppUser> userManager,
            SignInManager<AppUser> signInManager,
            ILogger<LoginController> logger)
        {
            _userManager = userManager;
            _signInManager = signInManager;
            _logger = logger;
        }


        // GİRİŞ EKRANI

        [HttpGet]
        public IActionResult SignIn()
        {
            if (User.Identity?.IsAuthenticated == true)
            {
                return RedirectToAction("Inbox", "Message");
            }

            return View(new UserLoginViewModel());
        }


        // GİRİŞ İŞLEMİ

        [HttpPost]
        [ValidateAntiForgeryToken]
        [EnableRateLimiting("LoginPolicy")]
        public async Task<IActionResult> SignIn(
            UserLoginViewModel model)
        {
            // 1. Model doğrulaması

            if (!ModelState.IsValid)
            {
                return View(model);
            }


            // 2. Kullanıcıyı bul

            string loginInput = model.Username.Trim();

            AppUser? user;

            if (loginInput.Contains('@'))
            {
                user = await _userManager
                    .FindByEmailAsync(loginInput);
            }
            else
            {
                user = await _userManager
                    .FindByNameAsync(loginInput);
            }


            // 3. Kullanıcı bulunamadıysa

            if (user == null)
            {
                return LoginFailed(model);
            }


            // 4. Hesap kilitli mi?

            if (await _userManager.IsLockedOutAsync(user))
            {
                _logger.LogWarning(
                    "Kilitli hesaba giriş denemesi. UserId: {UserId}",
                    user.Id);

                return LoginFailed(model);
            }


            // 5. E-posta doğrulanmamışsa

            if (!user.EmailConfirmed)
            {
                bool isPasswordCorrect =
                    await _userManager.CheckPasswordAsync(
                        user,
                        model.Password);

                if (!isPasswordCorrect)
                {
                    if (_userManager.SupportsUserLockout &&
                        await _userManager.GetLockoutEnabledAsync(user))
                    {
                        var failedResult =
                            await _userManager.AccessFailedAsync(user);

                        if (!failedResult.Succeeded)
                        {
                            _logger.LogWarning(
                                "Başarısız giriş sayısı güncellenemedi. " +
                                "UserId: {UserId}",
                                user.Id);
                        }
                    }

                    return LoginFailed(model);
                }

                if (await _userManager.IsLockedOutAsync(user))
                {
                    return LoginFailed(model);
                }

                ModelState.AddModelError(
                    "",
                    "E-posta adresiniz henüz doğrulanmamış. " +
                    "Lütfen e-posta adresinizi doğrulayınız.");

                return View(model);
            }


            // 6. Identity ile giriş yap

            var result =
                await _signInManager.PasswordSignInAsync(
                    user,
                    model.Password,
                    isPersistent: model.RememberMe,
                    lockoutOnFailure: true);


            // 7. Başarılı giriş

            if (result.Succeeded)
            {
                _logger.LogInformation(
                    "Kullanıcı başarıyla giriş yaptı. UserId: {UserId}",
                    user.Id);

                TempData.Remove("VerificationEmail");
                TempData.Remove("VerificationUserId");

                return RedirectToAction("Index", "Dashboard");
            }


            // 8. Hesap kilitliyse

            if (result.IsLockedOut)
            {
                _logger.LogWarning(
                    "Kilitli hesaba giriş denemesi. UserId: {UserId}",
                    user.Id);
            }


            // 9. Girişe izin verilmediyse

            if (result.IsNotAllowed)
            {
                _logger.LogWarning(
                    "Kullanıcının girişine izin verilmedi. " +
                    "UserId: {UserId}",
                    user.Id);
            }


            // 10. Başarısız giriş

            return LoginFailed(model);
        }


        // GENEL GİRİŞ HATA MESAJI

        private IActionResult LoginFailed(
            UserLoginViewModel model)
        {
            ModelState.AddModelError(
                "",
                "Giriş yapılamadı. Bilgilerinizi kontrol ediniz.");

            return View("SignIn", model);
        }
    }
}