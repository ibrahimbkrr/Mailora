using Microsoft.AspNetCore.Mvc.Rendering;

namespace MYAcademy_IdentityEmailProject.Models
{
    public class ConversationViewModel
    {
        public int SelectedId { get; set; }
        public string UserId { get; set; } = string.Empty;
        public bool IsLimited { get; set; }
        public List<SelectListItem> Categories { get; set; } = new();
        public List<ConversationMessageViewModel> Messages { get; set; } = new();
    }
}
