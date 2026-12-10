using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace MYAcademy_IdentityEmailProject.Controllers;
public partial class MessageController
{
    [HttpPost, ValidateAntiForgeryToken]
    public Task<IActionResult> ArchiveMessages(int[] ids) => UpdateInboxStates(ids, "archive");

    [HttpGet]
    public async Task<IActionResult> Archive(int page = 1, string? q = null)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();
        q = q?.Trim();
        if (q?.Length > 200) q = q[..200];
        var query = ActiveMessages(user.Id).AsNoTracking().Where(s => s.IsArchived);
        if (!string.IsNullOrEmpty(q)) query = query.Where(s => s.Message.Subject.Contains(q) ||
            s.Message.MessageBody.Contains(q) || s.Message.SenderEmail.Contains(q) || s.Message.ReceiverEmail.Contains(q));
        var total = await query.CountAsync();
        var pages = Math.Max(1, (int)Math.Ceiling(total / 20.0));
        page = Math.Clamp(page, 1, pages);
        ViewBag.IsTrash = false; ViewBag.IsArchive = true; ViewBag.UserId = user.Id;
        ViewBag.Total = total; ViewBag.Page = page; ViewBag.Pages = pages; ViewBag.SearchText = q;
        return View("MessageFolder", await query.Include(s => s.Message).ThenInclude(m => m.Category)
            .OrderByDescending(s => s.Message.SentDate).ThenByDescending(s => s.MessageId)
            .Skip((page - 1) * 20).Take(20).ToListAsync());
    }
}
