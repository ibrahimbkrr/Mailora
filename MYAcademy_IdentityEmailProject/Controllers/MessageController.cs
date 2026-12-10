using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.AspNetCore.RateLimiting;
using MYAcademy_IdentityEmailProject.Services;
using Microsoft.EntityFrameworkCore;
using MYAcademy_IdentityEmailProject.Context;
using MYAcademy_IdentityEmailProject.Entities;
using MYAcademy_IdentityEmailProject.Enums;
using MYAcademy_IdentityEmailProject.Models;
using System.Globalization;
using System.Net;
using System.Text.RegularExpressions;

namespace MYAcademy_IdentityEmailProject.Controllers
{
    [Authorize]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public partial class MessageController : Controller
    {
        private readonly EmailContext _emailContext;
        private readonly UserManager<AppUser> _userManager;

        private readonly IEmailService _emailService;
        private readonly ILogger<MessageController> _logger;

        public MessageController(UserManager<AppUser> userManager, EmailContext emailContext,
            IEmailService emailService, ILogger<MessageController> logger, AttachmentService attachments, RecipientService recipients, MessageDeliveryService delivery, NotificationService notifications)
        {
            _userManager = userManager;
            _emailContext = emailContext;
            _emailService = emailService;
            _logger = logger;
            _attachments = attachments; _recipients = recipients; _delivery = delivery; _notifications = notifications;
        }

        [HttpGet]
        public async Task<IActionResult> Inbox(int page = 1, string? q = null,
            int? categoryId = null, string sortOrder = "newest", string filter = "all", string? label = null)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();

            const int pageSize = 20;
            q = q?.Trim();
            if (q?.Length > 200) q = q[..200];
            sortOrder = sortOrder == "oldest" ? "oldest" : "newest";
            filter = filter is "unread" or "starred" ? filter : "all";

            // Sadece oturum açan alıcının silinmemiş, gönderilmiş mesajları.
            var inbox = _emailContext.Set<MessageUserState>().AsNoTracking()
                .Where(s => s.UserId == user.Id && (s.Message.ReceiverId == user.Id || s.Message.Recipients.Any(r => r.UserId == user.Id && r.DeliveryStatus == DeliveryStatus.Delivered))
                    && s.Message.Status == MessageStatus.Sent
                    && !s.IsArchived && !s.IsDeleted && !s.IsPermanentlyDeleted);

            var totalInboxCount = await inbox.CountAsync();
            var unreadCount = await inbox.CountAsync(s => !s.IsRead);
            var starredCount = await inbox.CountAsync(s => s.IsFavorite);
            var categories = await _emailContext.Categories.AsNoTracking()
                .OrderBy(c => c.CategoryName).ToListAsync();

            if (!categoryId.HasValue && !string.IsNullOrWhiteSpace(label))
                categoryId = categories.FirstOrDefault(c => c.CategoryName == label)?.CategoryId;

            var query = inbox;
            if (filter == "unread") query = query.Where(s => !s.IsRead);
            if (filter == "starred") query = query.Where(s => s.IsFavorite);
            // Zero is an Inbox filter sentinel only; message CategoryId remains null.
            if (categoryId == 0)
                query = query.Where(s => s.Message.CategoryId == null);
            else if (categoryId.HasValue)
                query = query.Where(s => s.Message.CategoryId == categoryId.Value);
            if (!string.IsNullOrWhiteSpace(q))
                query = query.Where(s => s.Message.SenderEmail.Contains(q)
                    || s.Message.Subject.Contains(q) || s.Message.MessageBody.Contains(q)
                    || (s.Message.Sender != null &&
                        ((s.Message.Sender.Name ?? "") + " " + (s.Message.Sender.Surname ?? "")).Contains(q)));

            int total = await query.CountAsync();
            int totalPages = (int)Math.Ceiling(total / (double)pageSize);
            page = Math.Clamp(page, 1, Math.Max(1, totalPages));

            var ordered = sortOrder == "oldest"
                ? query.OrderBy(s => s.Message.SentDate).ThenBy(s => s.MessageId)
                : query.OrderByDescending(s => s.Message.SentDate).ThenByDescending(s => s.MessageId);

            var rows = await ordered.Skip((page - 1) * pageSize).Take(pageSize)
                .Select(s => new InboxMessageViewModel
                {
                    MessageId = s.MessageId,
                    SenderName = s.Message.Sender == null ? "" :
                        (s.Message.Sender.Name ?? "") + " " + (s.Message.Sender.Surname ?? ""),
                    SenderEmail = s.Message.SenderEmail,
                    SenderImageUrl = s.Message.Sender == null ? null : s.Message.Sender.ImageUrl,
                    Subject = s.Message.Subject,
                    Preview = s.Message.MessageBody,
                    SentDate = s.Message.SentDate,
                    IsRead = s.IsRead,
                    IsFavorite = s.IsFavorite,
                    CategoryId = s.Message.CategoryId,
                    CategoryName = s.Message.Category == null ? null : s.Message.Category.CategoryName
                }).ToListAsync();

            foreach (var row in rows)
            {
                row.SenderName = row.SenderName.Trim();
                if (string.IsNullOrWhiteSpace(row.SenderName)) row.SenderName = row.SenderEmail;
                row.SenderInitials = string.Concat(row.SenderName.Split(' ', StringSplitOptions.RemoveEmptyEntries)
                    .Take(2).Select(p => p[0])).ToUpper(CultureInfo.GetCultureInfo("tr-TR"));
                if (row.SenderInitials.Length == 0) row.SenderInitials = "?";
                var text = WebUtility.HtmlDecode(Regex.Replace(row.Preview ?? "", "<[^>]+>", " "));
                text = Regex.Replace(text, @"\s+", " ").Trim();
                row.Preview = text.Length > 140 ? text[..140].TrimEnd() + "…" : text;
            }

            ViewBag.Categories = new SelectList(categories, "CategoryId", "CategoryName", categoryId);
            ViewBag.TotalInboxCount = totalInboxCount;
            ViewBag.StarredCount = starredCount;
            ViewBag.Filter = filter;
            ViewBag.UserEmail = user.Email;

            return View(new InboxViewModel
            {
                Messages = rows,
                TotalMessageCount = total,
                UnreadMessageCount = unreadCount,
                CurrentPage = page,
                PageSize = pageSize,
                TotalPages = totalPages,
                SearchText = q,
                SelectedCategoryId = categoryId,
                SortOrder = sortOrder
            });
        }

        [HttpGet]
        public async Task<IActionResult> CreateMessage()
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();
            return await ComposeViewAsync(new CreateMessageViewModel(), user);
        }

        [HttpGet]
        public Task<IActionResult> Reply(int id) => PrepareResponseAsync(id, false);

        [HttpGet]
        public Task<IActionResult> Forward(int id) => PrepareResponseAsync(id, true);

        private async Task<IActionResult> PrepareResponseAsync(int id, bool forward)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();
            var original = await ResponseSourceAsync(user.Id, id, forward);
            if (original == null) return NotFound();
            return await ComposeViewAsync(new CreateMessageViewModel
            {
                ReceiverEmail = forward ? "" : original.SenderEmail,
                Subject = ResponseSubject(original.Subject, forward),
                MessageBody = "",
                CategoryId = original.CategoryId
            }, user, replyId: forward ? null : id, forwardId: forward ? id : null);
        }

        private static string ResponseSubject(string subject, bool forward)
        {
            var prefix = forward ? "Fwd: " : "Re: ";
            var result = subject.StartsWith(prefix, StringComparison.OrdinalIgnoreCase)
                ? subject : prefix + subject;
            return result.Length > 250 ? result[..250] : result;
        }

        private static string BuildQuote(Message original, bool forward)
        {
            var quote = $"--- {(forward ? "İletilen mesaj" : "Orijinal mesaj")} ---\n" +
                $"Kimden: {original.SenderEmail}\nKime: {original.ReceiverEmail}\n" +
                $"Konu: {original.Subject}\n\n{original.MessageBody}";
            return quote.Length > 15000 ? quote[..15000] + "\n[İçerik kısaltıldı.]" : quote;
        }

        private Task<Message?> ResponseSourceAsync(string userId, int id, bool forward)
        {
            var query = forward ? ActiveMessages(userId) : ActiveInbox(userId);
            return query.AsNoTracking().Where(s => s.MessageId == id)
                .Select(s => s.Message).SingleOrDefaultAsync();
        }

        private async Task<IActionResult> ComposeViewAsync(CreateMessageViewModel model, AppUser user, int? draftId = null, int? replyId = null, int? forwardId = null)
        {
            var sourceId = replyId ?? forwardId;
            if (sourceId.HasValue)
            {
                var source = await ResponseSourceAsync(user.Id, sourceId.Value, forwardId.HasValue);
                if (source != null) ViewBag.QuotedPreview = BuildQuote(source, forwardId.HasValue);
            }
            var attachmentSourceId = draftId ?? forwardId;
            if (attachmentSourceId.HasValue)
                model.ExistingAttachments = await _emailContext.MessageAttachments.AsNoTracking()
                    .Where(a => a.MessageId == attachmentSourceId.Value &&
                        (a.Message.Status == MessageStatus.Draft && a.Message.SenderId == user.Id ||
                         a.Message.Status == MessageStatus.Sent && a.Message.UserStates.Any(s => s.UserId == user.Id && !s.IsDeleted && !s.IsPermanentlyDeleted)))
                    .Select(a => new AttachmentViewModel { Id = a.Id, FileName = a.FileName, Size = a.Size }).ToListAsync();
            foreach (var file in model.ExistingAttachments) file.IsRemoved = model.RemoveAttachmentIds.Contains(file.Id);
            ViewBag.ReplyId = replyId;
            ViewBag.ForwardId = forwardId;
            model.Categories = await _emailContext.Categories.AsNoTracking()
                .OrderBy(c => c.CategoryName)
                .Select(c => new SelectListItem { Value = c.CategoryId.ToString(), Text = c.CategoryName })
                .ToListAsync();
            ViewBag.DraftId = draftId;
            ViewBag.SenderName = $"{user.Name} {user.Surname}".Trim();
            ViewBag.SenderEmail = user.Email;
            return View("CreateMessage", model);
        }

        [HttpPost, ValidateAntiForgeryToken]
        [EnableRateLimiting("SendMessagePolicy")]
        [RequestSizeLimit(17 * 1024 * 1024)]
        [RequestFormLimits(MultipartBodyLengthLimit = 17 * 1024 * 1024)]
        public Task<IActionResult> CreateMessage(
            [Bind("ReceiverEmail,Cc,Bcc,Subject,MessageBody,CategoryId,Files,RemoveAttachmentIds,SubmissionId")] CreateMessageViewModel model,
            int? draftId = null, int? replyId = null, int? forwardId = null)
            => PersistMessageAsync(model, false, draftId, replyId, forwardId);

        [HttpGet]
        public async Task<IActionResult> Sendbox(string? q, int page = 1)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();
            q = q?.Trim();
            if (q?.Length > 200) q = q[..200];
            var query = _emailContext.Messages.AsNoTracking()
                .Where(m => m.SenderId == user.Id && m.Status == MessageStatus.Sent
                    && m.UserStates.Any(s => s.UserId == user.Id && !s.IsDeleted && !s.IsPermanentlyDeleted));
            if (!string.IsNullOrWhiteSpace(q))
                query = query.Where(m => m.Subject.Contains(q) || m.MessageBody.Contains(q) ||
                    m.ReceiverEmail.Contains(q) || m.Recipients.Any(r => r.Email.Contains(q)));
            const int pageSize = 20;
            var total = await query.CountAsync();
            var pages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
            page = Math.Clamp(page, 1, pages);
            ViewBag.Total = total;
            ViewBag.Page = page;
            ViewBag.Pages = pages;
            ViewBag.Search = q;
            ViewBag.PageSize = pageSize;
            var values = await query
                .Include(m => m.UserStates.Where(s => s.UserId == user.Id))
                .Include(m => m.Category)
                .Include(m => m.Receiver)
                .Include(m => m.Recipients)
                .OrderByDescending(m => m.SentDate).ThenByDescending(m => m.Id)
                .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
            // Eski Sendbox View modeliyle uyumluluk; bu değerler DB'ye yazılmaz.
            foreach (var message in values)
            {
                var state = message.UserStates.First(s => s.UserId == user.Id);
                message.IsRead = state.IsRead;
                message.IsFavorite = state.IsFavorite;
            }
            return View(values);
        }
        // Yalnızca giriş yapan alıcının aktif mesaj durumları.
        private IQueryable<MessageUserState> ActiveInbox(string userId)
        {
            return _emailContext.Set<MessageUserState>().Where(s =>
                s.UserId == userId && (s.Message.ReceiverId == userId || s.Message.Recipients.Any(r => r.UserId == userId && r.DeliveryStatus == DeliveryStatus.Delivered)) &&
                s.Message.Status == MessageStatus.Sent &&
                !s.IsDeleted && !s.IsPermanentlyDeleted);
        }

        [HttpGet]
        public async Task<IActionResult> Detail(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();
            var visible = ActiveMessages(user.Id);
            var selected = await visible.SingleOrDefaultAsync(s => s.MessageId == id);
            if (selected == null) return NotFound();

            // Walk only visible reply edges. Forward links never merge conversations.
            const int limit = 100;
            var ids = new HashSet<int> { id };
            var cursor = id;
            bool limited = false;
            for (int depth = 0; depth < 40; depth++)
            {
                var parent = await visible.AsNoTracking().Where(s => s.MessageId == cursor)
                    .Select(s => s.Message.ReplyToMessageId).SingleOrDefaultAsync();
                if (!parent.HasValue || ids.Contains(parent.Value)) break;
                if (!await visible.AnyAsync(s => s.MessageId == parent.Value)) break;
                ids.Add(parent.Value);
                cursor = parent.Value;
                if (depth == 39) limited = true;
            }
            var frontier = ids.ToArray();
            for (int depth = 0; depth < 40 && frontier.Length > 0 && ids.Count < limit; depth++)
            {
                var known = ids.ToArray();
                var children = await visible.AsNoTracking()
                    .Where(s => s.Message.ReplyToMessageId.HasValue &&
                        frontier.Contains(s.Message.ReplyToMessageId.Value) && !known.Contains(s.MessageId))
                    .OrderBy(s => s.Message.SentDate).ThenBy(s => s.MessageId)
                    .Select(s => s.MessageId).Take(limit - ids.Count + 1).ToListAsync();
                if (children.Count > limit - ids.Count) limited = true;
                frontier = children.Take(limit - ids.Count).ToArray();
                foreach (var child in frontier) ids.Add(child);
                if (depth == 39 && frontier.Length > 0) limited = true;
            }
            var threadIds = ids.ToArray();
            var rows = await visible.AsNoTracking().Where(s => threadIds.Contains(s.MessageId))
                .Include(s => s.Message).ThenInclude(m => m.Attachments)
                .Include(s => s.Message).ThenInclude(m => m.Recipients.Where(r => r.Kind != RecipientKind.Bcc || r.Message.SenderId == user.Id))
                .Include(s => s.Message).ThenInclude(m => m.Sender)
                .Include(s => s.Message).ThenInclude(m => m.Category)
                .OrderBy(s => s.Message.SentDate).ThenBy(s => s.MessageId).ToListAsync();
            var selectedRow = rows.SingleOrDefault(s => s.MessageId == id);
            if (selectedRow == null) return NotFound();
            // Only the explicitly opened incoming message is marked as read.
            if ((selectedRow.Message.SenderId != user.Id || selectedRow.Message.ReceiverId == user.Id || selectedRow.Message.Recipients.Any(r => r.UserId == user.Id)) && !selected.IsRead)
            {
                selected.IsRead = true;
                await _emailContext.SaveChangesAsync();
                selectedRow.IsRead = true;
            }
            var categories = await _emailContext.Categories.AsNoTracking().OrderBy(c => c.CategoryName)
                .Select(c => new SelectListItem { Value = c.CategoryId.ToString(), Text = c.CategoryName }).ToListAsync();
            return View(new ConversationViewModel
            {
                SelectedId = id,
                UserId = user.Id,
                IsLimited = limited || ids.Count == limit,
                Categories = categories,
                Messages = rows.Select(s => new ConversationMessageViewModel
                {
                    Id = s.MessageId,
                    Subject = s.Message.Subject,
                    SenderEmail = s.Message.SenderEmail,
                    SenderName = ($"{s.Message.Sender?.Name} {s.Message.Sender?.Surname}").Trim(),
                    SenderImageUrl = s.Message.Sender?.ImageUrl,
                    ReceiverEmail = s.Message.ReceiverEmail,
                    SentDate = s.Message.SentDate,
                    CategoryId = s.Message.CategoryId,
                    CategoryName = s.Message.Category?.CategoryName,
                    IsIncoming = s.Message.SenderId != user.Id || s.Message.ReceiverId == user.Id || s.Message.Recipients.Any(r => r.UserId == user.Id),
                    IsOwn = s.Message.SenderId == user.Id,
                    IsFavorite = s.IsFavorite,
                    IsRead = s.IsRead,
                    IsArchived = s.IsArchived,
                    Attachments = s.Message.Attachments.Select(a => new AttachmentViewModel { Id = a.Id, FileName = a.FileName, Size = a.Size }).ToList(),
                    Recipients = s.Message.Recipients.Select(r => new RecipientViewModel {
                        Email = r.Email, Kind = r.Kind.ToString(),
                        Status = s.Message.SenderId == user.Id ? (r.DeliveryStatus == DeliveryStatus.Delivered ? (r.UserId == null ? "SMTP kabul edildi" : "Dahili teslim edildi") :
                            r.DeliveryStatus == DeliveryStatus.Failed ? "Başarısız" : r.DeliveryStatus == DeliveryStatus.Pending ? "Beklemede" : "Doğrulanamadı") : null
                    }).ToList(),
                    ReplySubject = ResponseSubject(s.Message.Subject, false),
                    Body = s.Message.MessageBody
                }).ToList()
            });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleFavorite(int id, bool starred)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Unauthorized();
            if (!ModelState.IsValid || id <= 0) return BadRequest();
            var state = await ActiveMessages(user.Id).SingleOrDefaultAsync(s => s.MessageId == id);
            if (state == null) return NotFound();
            state.IsFavorite = starred;
            await _emailContext.SaveChangesAsync();
            return Json(new { success = true });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public Task<IActionResult> MarkAsRead(int[] ids) => UpdateInboxStates(ids, "read");

        [HttpPost]
        [ValidateAntiForgeryToken]
        public Task<IActionResult> MarkAsUnread(int[] ids) => UpdateInboxStates(ids, "unread");

        [HttpPost]
        [ValidateAntiForgeryToken]
        public Task<IActionResult> Delete(int[] ids) => UpdateInboxStates(ids, "delete");

        private async Task<IActionResult> UpdateInboxStates(int[] ids, string operation)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Unauthorized();
            if (!ModelState.IsValid || ids == null || ids.Length == 0 || ids.Length > 100 || ids.Any(id => id <= 0))
                return BadRequest();
            var distinctIds = ids.Distinct().ToArray();
            var source = operation is "delete" or "archive" ? ActiveMessages(user.Id) : ActiveInbox(user.Id);
            var states = await source
                .Where(s => distinctIds.Contains(s.MessageId)).ToListAsync();
            // Geçersiz veya başka kullanıcıya ait ID varsa hiçbir kayıt değiştirilmez.
            if (states.Count != distinctIds.Length) return NotFound();
            foreach (var state in states)
            {
                if (operation == "archive") state.IsArchived = true;
                else if (operation == "read") state.IsRead = true;
                else if (operation == "unread") state.IsRead = false;
                else if (operation == "delete")
                {
                    state.IsDeleted = true;
                    state.DeletedDate = DateTime.UtcNow;
                }
            }
            await _emailContext.SaveChangesAsync();
            return Json(new { success = true });
        }

        // Kullanıcı sadece gönderdiği veya aldığı mesajların kendi durumunu yönetebilir.
        private IQueryable<MessageUserState> OwnedMessages(string userId)
        {
            return _emailContext.Set<MessageUserState>().Where(s =>
                s.UserId == userId &&
                (s.Message.SenderId == userId || (s.Message.ReceiverId == userId || s.Message.Recipients.Any(r => r.UserId == userId && r.DeliveryStatus == DeliveryStatus.Delivered))) &&
                s.Message.Status == MessageStatus.Sent && !s.IsPermanentlyDeleted);
        }

        private IQueryable<MessageUserState> ActiveMessages(string userId)
            => OwnedMessages(userId).Where(s => !s.IsDeleted);

        [HttpGet]
        public Task<IActionResult> Starred(int page = 1) => FolderAsync(false, page);

        [HttpGet]
        public Task<IActionResult> Trash(int page = 1) => FolderAsync(true, page);

        private async Task<IActionResult> FolderAsync(bool trash, int page)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();
            var query = trash
                ? OwnedMessages(user.Id).Where(s => s.IsDeleted)
                : ActiveMessages(user.Id).Where(s => s.IsFavorite);
            const int pageSize = 20;
            var total = await query.CountAsync();
            var pages = Math.Max(1, (int)Math.Ceiling(total / (double)pageSize));
            page = Math.Clamp(page, 1, pages);
            var ordered = trash
                ? query.OrderByDescending(s => s.DeletedDate).ThenByDescending(s => s.MessageId)
                : query.OrderByDescending(s => s.Message.SentDate).ThenByDescending(s => s.MessageId);
            var rows = await ordered.AsNoTracking()
                .Include(s => s.Message).ThenInclude(m => m.Category)
                .Skip((page - 1) * pageSize).Take(pageSize).ToListAsync();
            ViewBag.IsTrash = trash;
            ViewBag.UserId = user.Id;
            ViewBag.Total = total;
            ViewBag.Page = page;
            ViewBag.Pages = pages;
            return View("MessageFolder", rows);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> FolderAction(int id, string operation, string? from, int page = 1, string? q = null)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();
            if (!ModelState.IsValid || id <= 0 || operation is not
                ("star" or "unstar" or "delete" or "restore" or "permanent" or "archive" or "unarchive")) return BadRequest();
            var query = operation is "restore" or "permanent"
                ? OwnedMessages(user.Id).Where(s => s.IsDeleted)
                : ActiveMessages(user.Id);
            var state = await query.SingleOrDefaultAsync(s => s.MessageId == id);
            if (state == null) return NotFound();
            switch (operation)
            {
                case "archive": state.IsArchived = true; break;
                case "unarchive": state.IsArchived = false; break;
                case "star": state.IsFavorite = true; break;
                case "unstar": state.IsFavorite = false; break;
                case "delete":
                    state.IsDeleted = true;
                    state.DeletedDate = DateTime.UtcNow;
                    break;
                case "restore":
                    state.IsDeleted = false;
                    state.DeletedDate = null;
                    break;
                case "permanent":
                    // Diğer kullanıcının mesajını silme; yalnızca kendi kopyasını gizle.
                    state.IsPermanentlyDeleted = true;
                    break;
            }
            await _emailContext.SaveChangesAsync();
            TempData["MessageSuccess"] = "Mesaj işlemi başarıyla tamamlandı.";
            if (from == "sendbox" && operation is ("star" or "unstar" or "delete"))
                return RedirectToAction(nameof(Sendbox), new { page = Math.Max(1, page), q = q?.Trim() is string search ? search[..Math.Min(search.Length, 200)] : null });
            return RedirectToAction(operation is "restore" or "permanent" ? nameof(Trash)
                : from == "archive" || operation is "archive" or "unarchive" ? nameof(Archive) : from == "sendbox" ? nameof(Sendbox) : nameof(Starred));
        }

        // Drafts are private to the sender; no recipient state exists until sending.
        private IQueryable<Message> DraftQuery(string userId) => _emailContext.Messages
            .Where(m => m.SenderId == userId && m.Status == MessageStatus.Draft);

        [HttpGet]
        public async Task<IActionResult> Drafts(int page = 1)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();
            var query = DraftQuery(user.Id).AsNoTracking();
            const int size = 20;
            int total = await query.CountAsync();
            int pages = Math.Max(1, (int)Math.Ceiling(total / (double)size));
            page = Math.Clamp(page, 1, pages);
            ViewBag.Total = total; ViewBag.Page = page; ViewBag.Pages = pages;
            return View(await query.Include(m => m.Category)
                .OrderByDescending(m => m.UpdatedDate ?? m.CreatedDate).ThenByDescending(m => m.Id)
                .Skip((page - 1) * size).Take(size).ToListAsync());
        }

        [HttpGet]
        public async Task<IActionResult> EditDraft(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();
            var draft = await DraftQuery(user.Id).AsNoTracking().Include(m => m.Recipients).SingleOrDefaultAsync(m => m.Id == id);
            if (draft == null) return NotFound();
            return await ComposeViewAsync(new CreateMessageViewModel
            {
                ReceiverEmail = draft.Recipients.Count == 0 ? draft.ReceiverEmail : string.Join(", ", draft.Recipients.Where(r => r.Kind == RecipientKind.To).Select(r => r.Email)),
                Cc = string.Join(", ", draft.Recipients.Where(r => r.Kind == RecipientKind.Cc).Select(r => r.Email)),
                Bcc = string.Join(", ", draft.Recipients.Where(r => r.Kind == RecipientKind.Bcc).Select(r => r.Email)),
                Subject = draft.Subject,
                MessageBody = draft.MessageBody,
                CategoryId = draft.CategoryId
            }, user, draft.Id, draft.ReplyToMessageId, draft.ForwardedMessageId);
        }

        [HttpPost, ValidateAntiForgeryToken]
        [EnableRateLimiting("SendMessagePolicy")]
        [RequestSizeLimit(17 * 1024 * 1024)]
        [RequestFormLimits(MultipartBodyLengthLimit = 17 * 1024 * 1024)]
        public Task<IActionResult> SaveDraft(
            [Bind("ReceiverEmail,Cc,Bcc,Subject,MessageBody,CategoryId,Files,RemoveAttachmentIds,SubmissionId")] DraftMessageViewModel model,
            int? draftId = null, int? replyId = null, int? forwardId = null)
            => PersistMessageAsync(new CreateMessageViewModel {
                ReceiverEmail = model.ReceiverEmail ?? "", Cc = model.Cc, Bcc = model.Bcc,
                Subject = model.Subject ?? "", MessageBody = model.MessageBody ?? "", CategoryId = model.CategoryId,
                Files = model.Files, RemoveAttachmentIds = model.RemoveAttachmentIds, SubmissionId = model.SubmissionId
            }, true, draftId, replyId, forwardId);

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> DiscardDraft(int id)
        {
            var user = await _userManager.GetUserAsync(User);
            if (user == null) return Challenge();
            if (!ModelState.IsValid || id <= 0) return BadRequest();
            // Unsent drafts have no recipient copy. Explicitly discard the private draft.
            var files = await _emailContext.MessageAttachments.AsNoTracking()
                .Where(a => a.MessageId == id && a.Message.SenderId == user.Id && a.Message.Status == MessageStatus.Draft).ToListAsync();
            var count = await DraftQuery(user.Id).Where(m => m.Id == id).ExecuteDeleteAsync();
            if (count != 1) return NotFound();
            _attachments.Delete(files);
            TempData["MessageSuccess"] = "Taslak silindi.";
            return RedirectToAction(nameof(Drafts));
        }
    }
}
