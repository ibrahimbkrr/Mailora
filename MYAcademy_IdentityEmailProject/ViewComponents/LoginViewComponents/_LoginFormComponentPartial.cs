using Microsoft.AspNetCore.Mvc;
using MYAcademy_IdentityEmailProject.Models;

namespace MYAcademy_IdentityEmailProject.ViewComponents.LoginViewComponents
{
    public class _LoginFormComponentPartial : ViewComponent
    {
        public IViewComponentResult Invoke(
            UserLoginViewModel model)
        {
            return View(model);
        }
    }
}