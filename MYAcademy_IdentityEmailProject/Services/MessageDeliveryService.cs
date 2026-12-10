using MailKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Options;
using MimeKit;
using MYAcademy_IdentityEmailProject.Entities;
using MYAcademy_IdentityEmailProject.Settings;

namespace MYAcademy_IdentityEmailProject.Services;

// Separate from account verification/reset mail. Envelope recipients are explicit;
// BCC addresses never enter MIME headers, including when a BCC recipient receives mail.
public class MessageDeliveryService(
    IOptions<SmtpSettings> options,
    AttachmentService files)
{
    public async Task SendAsync(
        Message message,
        MessageRecipient recipient)
    {
        var settings = options.Value;

        var security = settings.Port switch
        {
            465 => SecureSocketOptions.SslOnConnect,
            587 => SecureSocketOptions.StartTls,
            _ => throw new InvalidOperationException(
                "SMTP portu geçersiz.")
        };

        using var mail = new MimeMessage();

        var sender = MailboxAddress.Parse(settings.Email);

        mail.From.Add(
            new MailboxAddress(settings.DisplayName, sender.Address));

        mail.ReplyTo.Add(
            MailboxAddress.Parse(message.SenderEmail));

        foreach (var r in message.Recipients
                     .Where(r => r.Kind == RecipientKind.To))
        {
            mail.To.Add(MailboxAddress.Parse(r.Email));
        }

        foreach (var r in message.Recipients
                     .Where(r => r.Kind == RecipientKind.Cc))
        {
            mail.Cc.Add(MailboxAddress.Parse(r.Email));
        }

        mail.Subject = message.Subject;

        var body = new BodyBuilder
        {
            TextBody =
                $"Mailora göndereni: {message.SenderEmail}\n\n" +
                message.MessageBody
        };

        foreach (var attachment in message.Attachments)
        {
            body.Attachments.Add(
                attachment.FileName,
                await File.ReadAllBytesAsync(
                    files.GetPath(attachment.StorageName)),
                ContentType.Parse(attachment.ContentType));
        }

        mail.Body = body.ToMessageBody();

        using var client = new SmtpClient
        {
            Timeout = 30000
        };

        await client.ConnectAsync(
            settings.Host,
            settings.Port,
            security);

        await client.AuthenticateAsync(
            settings.Email,
            settings.Password);

        await client.SendAsync(
            mail,
            sender,
            new[] { MailboxAddress.Parse(recipient.Email) });

        // A disconnect error must not turn an accepted
        // SMTP transaction into a failed send.
        try
        {
            await client.DisconnectAsync(true);
        }
        catch
        {
        }
    }
}