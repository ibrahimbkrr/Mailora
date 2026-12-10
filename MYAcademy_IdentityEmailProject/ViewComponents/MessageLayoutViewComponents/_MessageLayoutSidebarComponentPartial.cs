using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MYAcademy_IdentityEmailProject.Context;
using MYAcademy_IdentityEmailProject.Entities;
using MYAcademy_IdentityEmailProject.Enums;
using MYAcademy_IdentityEmailProject.Models;

namespace MYAcademy_IdentityEmailProject.ViewComponents.MessageLayoutViewComponents
{
    public class _MessageLayoutSidebarComponentPartial : ViewComponent
    {
        private readonly EmailContext _context;
        private readonly UserManager<AppUser> _userManager;

        public _MessageLayoutSidebarComponentPartial(
            EmailContext context,
            UserManager<AppUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        public async Task<IViewComponentResult> InvokeAsync()
        {
            var user = await _userManager.GetUserAsync(HttpContext.User);

            var model = new SidebarViewModel();

            if (user == null)
            {
                return View(model);
            }

            // Kullanıcıya ait gönderilmiş mesajlar

            var ownedMessages = _context.MessageUserStates
                .AsNoTracking()
                .Where(s =>
                    s.UserId == user.Id &&
                    (
                        s.Message.SenderId == user.Id ||
                        (s.Message.ReceiverId == user.Id || s.Message.Recipients.Any(r => r.UserId == user.Id && r.DeliveryStatus == DeliveryStatus.Delivered))
                    ) &&
                    s.Message.Status == MessageStatus.Sent &&
                    !s.IsPermanentlyDeleted
                );

            // Aktif mesajlar

            var activeMessages = ownedMessages
                .Where(s => !s.IsDeleted);

            // Gelen kutusu

            var inboxMessages = activeMessages
                .Where(s => !s.IsArchived && (s.Message.ReceiverId == user.Id || s.Message.Recipients.Any(r => r.UserId == user.Id && r.DeliveryStatus == DeliveryStatus.Delivered)));

            // Okunmamış mesaj sayısı

            model.UnreadMessageCount = await inboxMessages
                .CountAsync(s => !s.IsRead);

            // Yıldızlı mesaj sayısı

            model.StarredMessageCount = await activeMessages
                .CountAsync(s => s.IsFavorite);

            // Taslak mesaj sayısı

            model.DraftMessageCount = await _context.Messages
                .AsNoTracking()
                .CountAsync(m =>
                    m.SenderId == user.Id &&
                    m.Status == MessageStatus.Draft
                );

            // Çöp kutusundaki mesaj sayısı

            model.TrashMessageCount = await ownedMessages
                .CountAsync(s => s.IsDeleted);

            model.ArchiveMessageCount = await activeMessages.CountAsync(s => s.IsArchived);

            // Kategori renkleri

            var colors = new[]
            {
                "#8B7FD6",
                "#5CC09A",
                "#EBA27A",
                "#6294DB",
                "#E07597",
                "#D4B45F",
                "#65B8C4",
                "#A58BD4"
            };

            // Dinamik kategoriler

            model.Categories = await _context.Categories
                .AsNoTracking()
                .OrderBy(c => c.CategoryName)
                .Select(c => new SidebarCategoryViewModel
                {
                    CategoryId = c.CategoryId,

                    CategoryName = c.CategoryName,

                    MessageCount = inboxMessages.Count(
                        s => s.Message.CategoryId == c.CategoryId
                    )
                })
                .ToListAsync();

            // Her kategoriye sabit bir renk ata

            foreach (var category in model.Categories)
            {
                category.Color =
                    colors[category.CategoryId % colors.Length];
            }

            return View(model);
        }
    }
}