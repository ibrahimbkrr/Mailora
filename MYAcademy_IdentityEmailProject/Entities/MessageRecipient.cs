namespace MYAcademy_IdentityEmailProject.Entities;
public enum RecipientKind { To, Cc, Bcc }
public enum DeliveryStatus { Pending, Delivered, Failed, Unknown }
public class MessageRecipient
{
    public int Id { get; set; }
    public int MessageId { get; set; }
    public Message Message { get; set; } = null!;
    public string Email { get; set; } = "";
    public string NormalizedEmail { get; set; } = "";
    public string? UserId { get; set; }
    public AppUser? User { get; set; }
    public RecipientKind Kind { get; set; }
    public DeliveryStatus DeliveryStatus { get; set; }
}
