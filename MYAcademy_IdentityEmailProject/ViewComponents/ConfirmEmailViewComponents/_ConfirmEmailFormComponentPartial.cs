using Microsoft.AspNetCore.Mvc;
using MYAcademy_IdentityEmailProject.Models;

namespace MYAcademy_IdentityEmailProject.ViewComponents.ConfirmEmailViewComponents
{
    public class _ConfirmEmailFormComponentPartial : ViewComponent
    {
        public IViewComponentResult Invoke(
            ConfirmEmailViewModel model)
        {
            return View(model);
        }
    }
}