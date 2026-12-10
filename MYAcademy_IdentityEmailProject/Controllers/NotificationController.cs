using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MYAcademy_IdentityEmailProject.Context;
using MYAcademy_IdentityEmailProject.Entities;
using MYAcademy_IdentityEmailProject.Services;
namespace MYAcademy_IdentityEmailProject.Controllers;
[Authorize]
[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]
public class NotificationController(UserManager<AppUser> users, EmailContext db, NotificationService notifications) : Controller
{
    [HttpGet]
    public async Task<IActionResult> List(int page = 1)
    {
        var user = await users.GetUserAsync(User);
        return user == null ? Challenge() : Json(await notifications.SnapshotAsync(user.Id, page));
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Read(int? id, bool all = false)
    {
        var user = await users.GetUserAsync(User);
        if (user == null) return Challenge();
        if (!ModelState.IsValid || (!all && (!id.HasValue || id <= 0))) return BadRequest();
        var query = notifications.Visible(user.Id);
        if (!all) query = query.Where(n => n.Id == id);
        await query.ExecuteUpdateAsync(s => s.SetProperty(n => n.IsRead, true));
        return Json(new { success = true });
    }
    [HttpPost, ValidateAntiForgeryToken]
    public async Task<IActionResult> Open(int id)
    {
        var user = await users.GetUserAsync(User);
        if (user == null) return Challenge();
        if (!ModelState.IsValid || id <= 0) return BadRequest();
        var notification = await notifications.Visible(user.Id).SingleOrDefaultAsync(n => n.Id == id);
        if (notification == null) return NotFound();
        notification.IsRead = true;
        await db.SaveChangesAsync();
        return RedirectToAction("Detail", "Message", new { id = notification.MessageId });
    }
}
