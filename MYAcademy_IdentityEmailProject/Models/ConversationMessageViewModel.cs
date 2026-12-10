namespace MYAcademy_IdentityEmailProject.Models
{
    public class ConversationMessageViewModel
    {
        public int Id { get; set; }
        public bool IsArchived { get; set; }
        public List<AttachmentViewModel> Attachments { get; set; } = new();
        public List<RecipientViewModel> Recipients { get; set; } = new();
        public string Subject { get; set; } = string.Empty;
        public string SenderName { get; set; } = string.Empty;
        public string SenderEmail { get; set; } = string.Empty;
        public string? SenderImageUrl { get; set; }
        public string ReceiverEmail { get; set; } = string.Empty;
        public DateTime? SentDate { get; set; }
        public int? CategoryId { get; set; }
        public string? CategoryName { get; set; }
        public bool IsIncoming { get; set; }
        public bool IsOwn { get; set; }
        public bool IsFavorite { get; set; }
        public bool IsRead { get; set; }
        public string ReplySubject { get; set; } = string.Empty;
        public string Body { get; set; } = string.Empty;
    }
}
