using System.Data.Common;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using MYAcademy_IdentityEmailProject.Entities;
using MYAcademy_IdentityEmailProject.Enums;
using MYAcademy_IdentityEmailProject.Models;
using MYAcademy_IdentityEmailProject.Services;

namespace MYAcademy_IdentityEmailProject.Controllers;

public partial class MessageController
{
    private readonly AttachmentService _attachments;
    private readonly RecipientService _recipients;
    private readonly MessageDeliveryService _delivery;
    private readonly NotificationService _notifications;

    private async Task<IActionResult> PersistMessageAsync(CreateMessageViewModel model, bool draft,
        int? draftId, int? replyId, int? forwardId)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();
        if (!user.EmailConfirmed || string.IsNullOrWhiteSpace(user.Email)) return Forbid();
        if (model.SubmissionId == Guid.Empty) ModelState.AddModelError("", "Gönderim kimliği geçersiz. Sayfayı yenileyiniz.");
        // A repeat POST does not repeat SMTP or create another message.
        var previous = await _emailContext.Messages.AsNoTracking()
            .FirstOrDefaultAsync(m => m.SenderId == user.Id && m.SubmissionId == model.SubmissionId);
        if (previous != null)
        {
            TempData["MessageWarning"] = "Bu işlem daha önce kaydedildi. Gönderim durumunu mesaj detayından kontrol ediniz.";
            return RedirectToAction(previous.Status == MessageStatus.Draft ? nameof(EditDraft) : nameof(Detail), new { id = previous.Id });
        }
        if (draftId.HasValue)
        {
            var existing = await DraftQuery(user.Id).AsNoTracking().SingleOrDefaultAsync(m => m.Id == draftId);
            if (existing == null) return NotFound();
            replyId = existing.ReplyToMessageId; forwardId = existing.ForwardedMessageId;
        }
        if (replyId.HasValue && forwardId.HasValue) return BadRequest();
        var sourceId = replyId ?? forwardId;
        var original = sourceId.HasValue ? await ResponseSourceAsync(user.Id, sourceId.Value, forwardId.HasValue) : null;
        if (sourceId.HasValue && original == null) return NotFound();
        model.Subject = model.Subject?.Trim() ?? "";
        model.MessageBody = model.MessageBody?.Trim() ?? "";
        if (model.Subject.Any(char.IsControl)) ModelState.AddModelError(nameof(model.Subject), "Konu geçersiz.");
        if (forwardId.HasValue && string.IsNullOrWhiteSpace(model.MessageBody)) ModelState.Remove(nameof(model.MessageBody));
        if (!draft && string.IsNullOrWhiteSpace(model.MessageBody) && !forwardId.HasValue)
            ModelState.AddModelError(nameof(model.MessageBody), "Mesaj içeriği boş olamaz.");
        if (model.CategoryId.HasValue && !await _emailContext.Categories.AnyAsync(c => c.CategoryId == model.CategoryId))
            ModelState.AddModelError(nameof(model.CategoryId), "Geçerli bir kategori seçiniz.");
        List<MessageRecipient> recipients = new();
        try
        {
            recipients = await _recipients.ParseAsync(model.ReceiverEmail, model.Cc, model.Bcc, draft);
            if (replyId.HasValue && (recipients.Count != 1 || !string.Equals(recipients[0].Email, original!.SenderEmail, StringComparison.OrdinalIgnoreCase)
                || recipients[0].Kind != RecipientKind.To))
                ModelState.AddModelError("", "Yanıt yalnızca orijinal göndericiye gönderilebilir.");
        }
        catch (RecipientValidationException ex) { ModelState.AddModelError("", ex.Message); }
        if (!ModelState.IsValid) return await ComposeViewAsync(model, user, draftId, replyId, forwardId);

        var created = new List<MessageAttachment>();
        var removed = new List<MessageAttachment>();
        Message message;
        bool commitAttempted = false;
        await using (var transaction = await _emailContext.Database.BeginTransactionAsync())
        {
            try
            {
                if (draftId.HasValue)
                {
                    // Hold the draft lock through attachment/recipient changes and commit.
                    var changed = await DraftQuery(user.Id).Where(m => m.Id == draftId)
                        .ExecuteUpdateAsync(s => s.SetProperty(m => m.UpdatedDate, (DateTime?)DateTime.UtcNow));
                    if (changed != 1) return NotFound();
                    message = await DraftQuery(user.Id).Include(m => m.Attachments).Include(m => m.Recipients)
                        .SingleAsync(m => m.Id == draftId);
                    removed = message.Attachments.Where(a => model.RemoveAttachmentIds.Contains(a.Id)).ToList();
                    if (model.RemoveAttachmentIds.Except(removed.Select(a => a.Id)).Any())
                        return BadRequest();
                    _emailContext.MessageRecipients.RemoveRange(message.Recipients);
                    message.Recipients.Clear();
                    // Delete previous recipient rows before inserting the same unique addresses.
                    await _emailContext.SaveChangesAsync();
                }
                else
                {
                    message = new Message { SenderId = user.Id, SenderEmail = user.Email };
                    _emailContext.Messages.Add(message);
                }
                var copies = new List<MessageAttachment>();
                if (!draftId.HasValue && forwardId.HasValue)
                {
                    var originals = await _emailContext.MessageAttachments.AsNoTracking().Where(a => a.MessageId == forwardId).ToListAsync();
                    if (model.RemoveAttachmentIds.Except(originals.Select(a => a.Id)).Any()) return BadRequest();
                    copies = originals.Where(a => !model.RemoveAttachmentIds.Contains(a.Id)).ToList();
                }
                else if (!draftId.HasValue && model.RemoveAttachmentIds.Count > 0) return BadRequest();
                created = await _attachments.StoreAsync(model.Files, message.Attachments.Except(removed), copies);
                foreach (var attachment in removed) { message.Attachments.Remove(attachment); _emailContext.MessageAttachments.Remove(attachment); }
                message.Attachments.AddRange(created);
                message.Recipients = recipients;
                message.SubmissionId = model.SubmissionId;
                message.ReceiverEmail = string.Join(", ", recipients.Where(r => r.Kind == RecipientKind.To).Select(r => r.Email));
                // Legacy field remains useful for old views; only the first To can populate it.
                message.ReceiverId = recipients.FirstOrDefault(r => r.Kind == RecipientKind.To)?.UserId;
                message.Subject = model.Subject;
                message.MessageBody = !draft && forwardId.HasValue ? model.MessageBody + "\n\n" + BuildQuote(original!, true) : model.MessageBody;
                message.CategoryId = model.CategoryId;
                message.ReplyToMessageId = replyId; message.ForwardedMessageId = forwardId;
                message.Status = draft ? MessageStatus.Draft : MessageStatus.Sent;
                message.SentDate = draft ? null : DateTime.UtcNow;
                message.UpdatedDate = DateTime.UtcNow;
                if (!draft)
                {
                    message.UserStates.Add(new MessageUserState { UserId = user.Id, IsRead = true });
                    foreach (var recipient in recipients)
                    {
                        if (recipient.UserId != null)
                        {
                            recipient.DeliveryStatus = DeliveryStatus.Delivered;
                            if (recipient.UserId != user.Id)
                            {
                                message.UserStates.Add(new MessageUserState { UserId = recipient.UserId });
                                _emailContext.Notifications.Add(new Notification { UserId = recipient.UserId, Message = message });
                            }
                        }
                    }
                }
                await _emailContext.SaveChangesAsync();
                commitAttempted = true;
                await transaction.CommitAsync();
            }
            catch (Exception ex) when (ex is InvalidOperationException or IOException or DbUpdateException or DbException or UnauthorizedAccessException)
            {
                try { await transaction.RollbackAsync(); } catch { }
                // A commit response can be lost after SQL has committed; never delete those files.
                if (!commitAttempted) _attachments.Delete(created);
                _emailContext.ChangeTracker.Clear();
                ModelState.AddModelError("", ex is AttachmentValidationException ? ex.Message :
                    "Mesaj kaydı doğrulanamadı. Yeniden göndermeden önce taslakları ve gönderilenleri kontrol ediniz; dosyalar yeniden seçilmelidir.");
                return await ComposeViewAsync(model, user, draftId, replyId, forwardId);
            }
        }
        _attachments.Delete(removed);
        if (draft)
        {
            TempData["MessageSuccess"] = "Taslak ve dosya ekleri kaydedildi.";
            return RedirectToAction(nameof(Drafts));
        }
        try { await _notifications.PublishAsync(message.Recipients.Where(r => r.UserId != null).Select(r => r.UserId!).Distinct()); }
        catch (Exception) { _logger.LogWarning("Anlık bildirim iletilemedi; bildirim geçmişi korunuyor."); }
        // Persist an uncertain state BEFORE contacting SMTP. Never automatically resend it.
        bool uncertain = false;
        foreach (var recipient in message.Recipients.Where(r => r.UserId == null))
        {
            recipient.DeliveryStatus = DeliveryStatus.Unknown;
            try { await _emailContext.SaveChangesAsync(); }
            catch (DbUpdateException) { uncertain = true; break; }
            try
            {
                await _delivery.SendAsync(message, recipient);
                recipient.DeliveryStatus = DeliveryStatus.Delivered;
            }
            catch (MailKit.Net.Smtp.SmtpCommandException ex) when (ex.ErrorCode == MailKit.Net.Smtp.SmtpErrorCode.RecipientNotAccepted)
            { recipient.DeliveryStatus = DeliveryStatus.Failed; }
            catch (Exception) { recipient.DeliveryStatus = DeliveryStatus.Unknown; }
            try { await _emailContext.SaveChangesAsync(); }
            catch (DbUpdateException) { uncertain = true; break; }
        }
        if (uncertain || message.Recipients.Any(r => r.DeliveryStatus != DeliveryStatus.Delivered))
            TempData["MessageWarning"] = "Bazı alıcılara gönderim başarısız, beklemede veya doğrulanamadı. Detaydaki alıcı durumlarını kontrol edin; belirsiz gönderimleri tekrar göndermeyin.";
        else TempData["MessageSuccess"] = "Dahili mesajlar kaydedildi; harici gönderimler SMTP tarafından kabul edildi.";
        return RedirectToAction(nameof(Detail), new { id = message.Id });
    }

    [HttpGet]
    public async Task<IActionResult> DownloadAttachment(int id)
    {
        var user = await _userManager.GetUserAsync(User);
        if (user == null) return Challenge();
        var attachment = await _emailContext.MessageAttachments.AsNoTracking().SingleOrDefaultAsync(a => a.Id == id &&
            (a.Message.Status == MessageStatus.Draft && a.Message.SenderId == user.Id ||
             a.Message.Status == MessageStatus.Sent && a.Message.UserStates.Any(s => s.UserId == user.Id && !s.IsPermanentlyDeleted)));
        if (attachment == null) return NotFound();
        var file = _attachments.GetPath(attachment.StorageName);
        if (!System.IO.File.Exists(file)) return NotFound();
        Response.Headers["X-Content-Type-Options"] = "nosniff";
        return PhysicalFile(file, attachment.ContentType, attachment.FileName);
    }
}
