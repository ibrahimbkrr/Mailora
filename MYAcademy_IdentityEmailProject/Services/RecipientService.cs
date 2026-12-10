using System.Net.Mail;
using Microsoft.AspNetCore.Identity;
using MYAcademy_IdentityEmailProject.Entities;
namespace MYAcademy_IdentityEmailProject.Services;

public class RecipientValidationException(string message) : InvalidOperationException(message) { }

public class RecipientService(UserManager<AppUser> users)
{
    public const int MaxRecipients = 20;
    public async Task<List<MessageRecipient>> ParseAsync(string? to, string? cc, string? bcc, bool draft)
    {
        var result = new List<MessageRecipient>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var usersSeen = new HashSet<string>();
        foreach (var (value, kind) in new[] { (to, RecipientKind.To), (cc, RecipientKind.Cc), (bcc, RecipientKind.Bcc) })
        {
            foreach (var raw in (value ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries))
            {
                if (raw.Length > 256 || raw.Any(char.IsControl) || !MailAddress.TryCreate(raw, out var address) ||
                    !string.Equals(address.Address, raw, StringComparison.OrdinalIgnoreCase))
                    throw new RecipientValidationException("Geçerli e-posta adreslerini virgülle ayırınız.");
                if (!seen.Add(raw)) throw new RecipientValidationException("Aynı alıcı To, CC ve BCC alanlarında tekrarlanamaz.");
                if (seen.Count > MaxRecipients) throw new RecipientValidationException("En fazla 20 alıcı ekleyebilirsiniz.");
                var user = await users.FindByEmailAsync(raw);
                if (user != null && !usersSeen.Add(user.Id)) throw new RecipientValidationException("Aynı kullanıcı birden fazla alıcı olamaz.");
                if (!draft && user != null && !user.EmailConfirmed)
                    throw new RecipientValidationException("Alıcılardan birine şu anda mesaj gönderilemiyor.");
                result.Add(new MessageRecipient { Email = user?.Email ?? raw, NormalizedEmail = users.NormalizeEmail(raw)!,
                    UserId = user?.Id, Kind = kind });
            }
        }
        if (!draft && !result.Any(r => r.Kind == RecipientKind.To))
            throw new RecipientValidationException("En az bir Kime alıcısı ekleyiniz.");
        return result;
    }
}
