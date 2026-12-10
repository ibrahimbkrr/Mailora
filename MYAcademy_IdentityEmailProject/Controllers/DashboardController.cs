using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MYAcademy_IdentityEmailProject.Context;
using MYAcademy_IdentityEmailProject.Entities;
using MYAcademy_IdentityEmailProject.Enums;
using MYAcademy_IdentityEmailProject.Models;
using System.Globalization;

namespace MYAcademy_IdentityEmailProject.Controllers
{
    [Authorize]
    [ResponseCache(
        Duration = 0,
        Location = ResponseCacheLocation.None,
        NoStore = true)]
    public class DashboardController : Controller
    {
        private readonly EmailContext _context;
        private readonly UserManager<AppUser> _userManager;

        public DashboardController(
            EmailContext context,
            UserManager<AppUser> userManager)
        {
            _context = context;
            _userManager = userManager;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var user = await _userManager.GetUserAsync(User);

            if (user == null)
                return Challenge();


            // Kullanıcıya ait mesajlar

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


            // Gelen mesajlar

            var inboxMessages = activeMessages
                .Where(s => !s.IsArchived && (s.Message.ReceiverId == user.Id || s.Message.Recipients.Any(r => r.UserId == user.Id && r.DeliveryStatus == DeliveryStatus.Delivered)));


            // Gönderilen mesajlar

            var sentMessages = activeMessages
                .Where(s => s.Message.SenderId == user.Id);


            // Kullanıcı adı

            var fullName =
                $"{user.Name} {user.Surname}".Trim();

            if (string.IsNullOrWhiteSpace(fullName))
                fullName = user.UserName ?? "Kullanıcı";


            // Dashboard istatistikleri

            var model = new DashboardViewModel
            {
                FullName = fullName,

                InboxCount = await inboxMessages.CountAsync(),
                UncategorizedInboxCount = await inboxMessages.CountAsync(s => s.Message.CategoryId == null),
                ArchiveCount = await activeMessages.CountAsync(s => s.IsArchived),

                SentCount = await sentMessages.CountAsync(),

                UnreadCount = await inboxMessages
                    .CountAsync(s => !s.IsRead),

                StarredCount = await activeMessages
                    .CountAsync(s => s.IsFavorite),

                TrashCount = await ownedMessages
                    .CountAsync(s => s.IsDeleted),

                DraftCount = await _context.Messages
                    .AsNoTracking()
                    .CountAsync(m =>
                        m.SenderId == user.Id &&
                        m.Status == MessageStatus.Draft)
            };


            // Okunma oranı

            model.ReadCount = Math.Max(
                0,
                model.InboxCount - model.UnreadCount);

            model.ReadPercentage = model.InboxCount == 0
                ? 0
                : (int)Math.Round(
                    model.ReadCount * 100.0 /
                    model.InboxCount);


            // Son 5 gelen mesaj

            model.RecentMessages = await inboxMessages

                .OrderByDescending(s => s.Message.SentDate)
                .ThenByDescending(s => s.MessageId)

                .Take(5)

                .Select(s => new DashboardRecentMessageViewModel
                {
                    MessageId = s.MessageId,

                    SenderName = s.Message.Sender == null
                        ? s.Message.SenderEmail
                        : (s.Message.Sender.Name ?? "") + " " +
                          (s.Message.Sender.Surname ?? ""),

                    SenderEmail = s.Message.SenderEmail,

                    SenderImageUrl = s.Message.Sender == null
                        ? null
                        : s.Message.Sender.ImageUrl,

                    Subject = s.Message.Subject,

                    SentDate = s.Message.SentDate,

                    IsRead = s.IsRead,

                    CategoryName = s.Message.Category == null
                        ? null
                        : s.Message.Category.CategoryName
                })

                .ToListAsync();


            foreach (var message in model.RecentMessages)
            {
                message.SenderName = message.SenderName.Trim();

                if (string.IsNullOrWhiteSpace(message.SenderName))
                    message.SenderName = message.SenderEmail;
            }


            // Kategori dağılımı

            model.Categories = await _context.Categories
                .AsNoTracking()

                .OrderBy(c => c.CategoryName)

                .Select(c => new DashboardCategoryViewModel
                {
                    CategoryId = c.CategoryId,

                    CategoryName = c.CategoryName,

                    MessageCount = inboxMessages.Count(
                        s => s.Message.CategoryId == c.CategoryId)
                })

                .ToListAsync();


            // Sidebar ile aynı kategori renkleri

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

            foreach (var category in model.Categories)
            {
                category.Color =
                    colors[category.CategoryId % colors.Length];
            }


            // Son 7 günlük mesaj trafiği (UTC)

            var today = DateTime.UtcNow.Date;

            var startDate = today.AddDays(-6);

            var endDate = today.AddDays(1);

            var tr = CultureInfo.GetCultureInfo("tr-TR");


            var recentStates = await activeMessages
                .Where(s => s.Message.SentDate.HasValue && s.Message.SentDate.Value >= startDate && s.Message.SentDate.Value < endDate)
                .Select(s => new {
                    Date = s.Message.SentDate!.Value.Date,
                    Incoming = s.Message.ReceiverId == user.Id || s.Message.Recipients.Any(r => r.UserId == user.Id && r.DeliveryStatus == DeliveryStatus.Delivered),
                    Outgoing = s.Message.SenderId == user.Id
                }).ToListAsync();
            var weeklyMessages = recentStates.GroupBy(s => s.Date)
                .Select(g => new { Date = g.Key, ReceivedCount = g.Count(s => s.Incoming), SentCount = g.Count(s => s.Outgoing) }).ToList();

            for (int i = 0; i < 7; i++)
            {
                var day = startDate.AddDays(i);

                var activity = weeklyMessages
                    .FirstOrDefault(x => x.Date == day);

                model.WeeklyActivity.Add(
                    new DashboardActivityViewModel
                    {
                        Day = day.ToString("ddd", tr),

                        ReceivedCount =
                            activity?.ReceivedCount ?? 0,

                        SentCount =
                            activity?.SentCount ?? 0
                    });
            }


            return View(model);
        }
    }
}