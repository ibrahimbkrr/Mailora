namespace MYAcademy_IdentityEmailProject.Models
{
    public class InboxMessageViewModel
    {
        public int MessageId { get; set; }

        public string SenderName { get; set; } = string.Empty;

        public string SenderEmail { get; set; } = string.Empty;

        public string? SenderImageUrl { get; set; }

        public string SenderInitials { get; set; } = string.Empty;

        public string Subject { get; set; } = string.Empty;

        public string Preview { get; set; } = string.Empty;

        public DateTime? SentDate { get; set; }

        public bool IsRead { get; set; }

        public bool IsFavorite { get; set; }

        public int? CategoryId { get; set; }

        public string? CategoryName { get; set; }
    }
}