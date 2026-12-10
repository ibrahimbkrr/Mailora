using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace MYAcademy_IdentityEmailProject.Models
{
    public class DraftMessageViewModel
    {

        [StringLength(6000)] public string? Cc { get; set; }
        [StringLength(6000)] public string? Bcc { get; set; }
        public Guid SubmissionId { get; set; } = Guid.NewGuid();
        public List<IFormFile> Files { get; set; } = new();
        public List<int> RemoveAttachmentIds { get; set; } = new();
        public List<AttachmentViewModel> ExistingAttachments { get; set; } = new();
        public int? Id { get; set; }

        [StringLength(6000)]
        public string? ReceiverEmail { get; set; }

        [StringLength(250)]
        public string? Subject { get; set; }

        [StringLength(20000)]
        public string? MessageBody { get; set; }

        [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir kategori seçiniz.")]
        public int? CategoryId { get; set; }

        public List<SelectListItem> Categories { get; set; }
            = new();
    }
}