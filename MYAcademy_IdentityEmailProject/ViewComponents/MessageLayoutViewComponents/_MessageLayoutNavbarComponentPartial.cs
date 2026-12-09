using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using MYAcademy_IdentityEmailProject.Entities;
using MYAcademy_IdentityEmailProject.Models;
using System.Globalization;

namespace MYAcademy_IdentityEmailProject.ViewComponents.MessageLayoutViewComponents
{
    public class _MessageLayoutNavbarComponentPartial : ViewComponent
    {
        private readonly UserManager<AppUser> _userManager;

        public _MessageLayoutNavbarComponentPartial(
            UserManager<AppUser> userManager)
        {
            _userManager = userManager;
        }


        public async Task<IViewComponentResult> InvokeAsync()
        {
            // Giriş yapan kullanıcıyı getir.

            var user = await _userManager.GetUserAsync(
                HttpContext.User);


            // Kullanıcı bulunamadıysa boş model döndür.

            if (user == null)
            {
                return View(new NavbarUserViewModel
                {
                    FullName = "Kullanıcı",
                    Initials = "K"
                });
            }


            // Ad ve soyadı birleştir.

            string fullName =
                $"{user.Name} {user.Surname}".Trim();

            if (string.IsNullOrWhiteSpace(fullName))
            {
                fullName = user.UserName ?? "Kullanıcı";
            }


            // Navbar modelini oluştur.

            var model = new NavbarUserViewModel
            {
                FullName = fullName,

                Username = user.UserName ?? string.Empty,

                Email = user.Email ?? string.Empty,

                ImageUrl = user.ImageUrl,

                Initials = GetInitials(
                    user.Name,
                    user.Surname,
                    user.UserName)
            };


            return View(model);
        }


        // Kullanıcının baş harflerini oluştur.

        private static string GetInitials(
            string? name,
            string? surname,
            string? username)
        {
            string initials = string.Empty;

            if (!string.IsNullOrWhiteSpace(name))
            {
                initials += name.Trim()[0];
            }

            if (!string.IsNullOrWhiteSpace(surname))
            {
                initials += surname.Trim()[0];
            }

            if (string.IsNullOrWhiteSpace(initials))
            {
                initials = !string.IsNullOrWhiteSpace(username)
                    ? username.Trim()[0].ToString()
                    : "K";
            }

            return initials.ToUpper(
                CultureInfo.GetCultureInfo("tr-TR"));
        }
    }
}