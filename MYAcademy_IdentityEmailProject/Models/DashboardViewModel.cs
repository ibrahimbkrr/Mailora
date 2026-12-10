namespace MYAcademy_IdentityEmailProject.Models
{
    public class DashboardViewModel
    {
        public string FullName { get; set; } = string.Empty;

        public int ArchiveCount { get; set; }
        public int UncategorizedInboxCount { get; set; }

        public int InboxCount { get; set; }

        public int SentCount { get; set; }

        public int UnreadCount { get; set; }

        public int StarredCount { get; set; }

        public int DraftCount { get; set; }

        public int TrashCount { get; set; }

        public int ReadCount { get; set; }

        public int ReadPercentage { get; set; }

        public List<DashboardRecentMessageViewModel> RecentMessages
        { get; set; } = new();

        public List<DashboardCategoryViewModel> Categories
        { get; set; } = new();

        public List<DashboardActivityViewModel> WeeklyActivity
        { get; set; } = new();
    }


    public class DashboardRecentMessageViewModel
    {
        public int MessageId { get; set; }

        public string SenderName { get; set; } = string.Empty;

        public string SenderEmail { get; set; } = string.Empty;

        public string? SenderImageUrl { get; set; }

        public string Subject { get; set; } = string.Empty;

        public DateTime? SentDate { get; set; }

        public bool IsRead { get; set; }

        public string? CategoryName { get; set; }
    }


    public class DashboardCategoryViewModel
    {
        public int CategoryId { get; set; }

        public string CategoryName { get; set; } = string.Empty;

        public int MessageCount { get; set; }

        public string Color { get; set; } = string.Empty;
    }


    public class DashboardActivityViewModel
    {
        public string Day { get; set; } = string.Empty;

        public int ReceivedCount { get; set; }

        public int SentCount { get; set; }
    }
}