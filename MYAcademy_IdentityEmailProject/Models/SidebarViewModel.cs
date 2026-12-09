namespace MYAcademy_IdentityEmailProject.Models
{
    public class SidebarViewModel
    {
        public int UnreadMessageCount { get; set; }

        public int StarredMessageCount { get; set; }

        public int DraftMessageCount { get; set; }

        public int TrashMessageCount { get; set; }

        public List<SidebarCategoryViewModel> Categories { get; set; }
            = new();
    }
}