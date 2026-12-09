using Microsoft.AspNetCore.Mvc;
using MYAcademy_IdentityEmailProject.Models;

namespace MYAcademy_IdentityEmailProject.ViewComponents.RegisterViewComponents
{
    public class _RegisterSignUpComponentPartial : ViewComponent
    {
        public IViewComponentResult Invoke(
            UserRegisterViewModel model)
        {
            return View(model);
        }
    }
}