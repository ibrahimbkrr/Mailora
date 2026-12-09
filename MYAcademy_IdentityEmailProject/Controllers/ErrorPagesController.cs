using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace MYAcademy_IdentityEmailProject.Controllers
{
    [AllowAnonymous]
    [ResponseCache(
        Duration = 0,
        Location = ResponseCacheLocation.None,
        NoStore = true)]
    public class ErrorPagesController : Controller
    {
        [HttpGet]
        public IActionResult Page401()
        {
            Response.StatusCode = 401;
            return View("ErrorPage", 401);
        }

        [HttpGet]
        public IActionResult Page403()
        {
            Response.StatusCode = 403;
            return View("ErrorPage", 403);
        }

        [HttpGet]
        public IActionResult Page404()
        {
            Response.StatusCode = 404;
            return View("ErrorPage", 404);
        }
    }
}