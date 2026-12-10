using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using MYAcademy_IdentityEmailProject.Entities;

namespace MYAcademy_IdentityEmailProject.Controllers
{
    [Authorize]
    [ResponseCache(
        Duration = 0,
        Location = ResponseCacheLocation.None,
        NoStore = true)]
    public class LogoutController : Controller
    {
        private readonly SignInManager<AppUser> _signInManager;
        private readonly ILogger<LogoutController> _logger;

        public LogoutController(
            SignInManager<AppUser> signInManager,
            ILogger<LogoutController> logger)
        {
            _signInManager = signInManager;
            _logger = logger;
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        [ActionName("SignOut")]
        public async Task<IActionResult> SignOutUser()
        {
            await _signInManager.SignOutAsync();

            TempData.Clear();

            _logger.LogInformation(
                "Kullanıcı hesabından çıkış yaptı.");

            return RedirectToAction("SignIn", "Login");
        }
    }
}