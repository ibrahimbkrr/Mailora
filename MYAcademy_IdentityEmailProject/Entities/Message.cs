using MYAcademy_IdentityEmailProject.Enums;

namespace MYAcademy_IdentityEmailProject.Entities
{
    public class Message
    {
        public int Id { get; set; }
        public Guid? SubmissionId { get; set; }
        public List<MessageAttachment> Attachments { get; set; } = new();
        public List<MessageRecipient> Recipients { get; set; } = new();

        public string Subject { get; set; } = string.Empty;

        public string MessageBody { get; set; } = string.Empty;

        public string SenderEmail { get; set; } = string.Empty;

        public string ReceiverEmail { get; set; } = string.Empty;

        // Gönderen kullanıcı ilişkisi
        public string? SenderId { get; set; }

        public AppUser? Sender { get; set; }

        // Alıcı kullanıcı ilişkisi
        public string? ReceiverId { get; set; }

        public AppUser? Receiver { get; set; }

        // Tarih bilgileri
        public DateTime? SentDate { get; set; }

        public DateTime? CreatedDate { get; set; } = DateTime.UtcNow;

        public DateTime? UpdatedDate { get; set; }

        // Mesajın genel durumu
        public MessageStatus Status { get; set; } = MessageStatus.Sent;

        // Mevcut durum alanları (geçiş sürecinde korunacak)
        public bool IsRead { get; set; }

        public bool IsFavorite { get; set; }

        // Kategori ilişkisi
        public int? CategoryId { get; set; }

        public Category? Category { get; set; } = null!;

        // Yanıtlanan mesaj ilişkisi
        public int? ReplyToMessageId { get; set; }

        public Message? ReplyToMessage { get; set; }

        // İletilen mesaj ilişkisi
        public int? ForwardedMessageId { get; set; }

        public Message? ForwardedMessage { get; set; }

        // Kullanıcıya özel mesaj durumları
        public List<MessageUserState> UserStates { get; set; } = new();
    }
}