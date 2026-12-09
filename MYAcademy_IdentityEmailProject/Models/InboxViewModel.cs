namespace MYAcademy_IdentityEmailProject.Models
{
    public class InboxViewModel
    {
        public List<InboxMessageViewModel> Messages { get; set; }
            = new();

        public int TotalMessageCount { get; set; }

        public int UnreadMessageCount { get; set; }

        public int CurrentPage { get; set; } = 1;

        public int PageSize { get; set; } = 20;

        public int TotalPages { get; set; }

        public string? SearchText { get; set; }

        public int? SelectedCategoryId { get; set; }

        public string SortOrder { get; set; } = "newest";
    }
}