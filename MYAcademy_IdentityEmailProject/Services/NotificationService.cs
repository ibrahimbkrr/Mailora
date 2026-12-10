using Microsoft.AspNetCore.SignalR;
using Microsoft.EntityFrameworkCore;
using MYAcademy_IdentityEmailProject.Context;
using MYAcademy_IdentityEmailProject.Entities;
using MYAcademy_IdentityEmailProject.Enums;
using MYAcademy_IdentityEmailProject.Hubs;
namespace MYAcademy_IdentityEmailProject.Services;
public class NotificationService(EmailContext db, IHubContext<NotificationHub> hub)
{
    public IQueryable<Notification> Visible(string userId) => db.Notifications.Where(n => n.UserId == userId &&
        n.Message.Status == MessageStatus.Sent && n.Message.UserStates.Any(s => s.UserId == userId && !s.IsDeleted && !s.IsPermanentlyDeleted));
    public async Task<object> SnapshotAsync(string userId, int page = 1)
    {
        var states = db.MessageUserStates.AsNoTracking().Where(s => s.UserId == userId &&
            s.Message.Status == MessageStatus.Sent && !s.IsPermanentlyDeleted);
        var inbox = states.Where(s => !s.IsDeleted && !s.IsArchived &&
            (s.Message.ReceiverId == userId || s.Message.Recipients.Any(r => r.UserId == userId && r.DeliveryStatus == DeliveryStatus.Delivered)));
        var notifications = Visible(userId).AsNoTracking();
        var total = await notifications.CountAsync();
        var pages = Math.Max(1, (int)Math.Ceiling(total / 20.0));
        page = Math.Clamp(page, 1, pages);
        return new {
            page, pages,
            unread = await notifications.CountAsync(n => !n.IsRead),
            inbox = await inbox.CountAsync(s => !s.IsRead),
            starred = await states.CountAsync(s => !s.IsDeleted && s.IsFavorite),
            archive = await states.CountAsync(s => !s.IsDeleted && s.IsArchived),
            trash = await states.CountAsync(s => s.IsDeleted),
            drafts = await db.Messages.CountAsync(m => m.SenderId == userId && m.Status == MessageStatus.Draft),
            categories = await inbox.GroupBy(s => s.Message.CategoryId).Select(g => new { id = g.Key, count = g.Count() }).ToListAsync(),
            items = await notifications.OrderByDescending(n => n.CreatedDate).ThenByDescending(n => n.Id)
                .Skip((page - 1) * 20).Take(20)
                .Select(n => new { n.Id, n.MessageId, n.IsRead, n.CreatedDate, n.Message.Subject }).ToListAsync()
        };
    }
    public async Task PublishAsync(IEnumerable<string> userIds)
    {
        foreach (var id in userIds.Distinct())
            await hub.Clients.User(id).SendAsync("NewMessage");
    }
}
