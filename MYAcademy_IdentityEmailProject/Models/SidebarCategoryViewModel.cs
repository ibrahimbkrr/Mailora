namespace MYAcademy_IdentityEmailProject.Models
{
    public class SidebarCategoryViewModel
    {
        public int CategoryId { get; set; }

        public string CategoryName { get; set; } = string.Empty;

        public string Color { get; set; } = string.Empty;

        public int MessageCount { get; set; }
    }
}