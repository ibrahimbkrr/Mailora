using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace MYAcademy_IdentityEmailProject.Models
{
    public class CreateMessageViewModel
    {

        [StringLength(6000)] public string? Cc { get; set; }
        [StringLength(6000)] public string? Bcc { get; set; }
        public Guid SubmissionId { get; set; } = Guid.NewGuid();
        public List<IFormFile> Files { get; set; } = new();
        public List<int> RemoveAttachmentIds { get; set; } = new();
        public List<AttachmentViewModel> ExistingAttachments { get; set; } = new();
        [Required(ErrorMessage = "Alıcı adresi boş bırakılamaz.")]
        
        [StringLength(6000)]
        [Display(Name = "Alıcı")]
        public string ReceiverEmail { get; set; } = string.Empty;

        [Required(ErrorMessage = "Konu boş bırakılamaz.")]
        [StringLength(250, ErrorMessage = "Konu en fazla 250 karakter olabilir.")]
        [Display(Name = "Konu")]
        public string Subject { get; set; } = string.Empty;

        [Required(ErrorMessage = "Mesaj içeriği boş bırakılamaz.")]
        [StringLength(20000, ErrorMessage = "Mesaj en fazla 20000 karakter olabilir.")]
        [Display(Name = "Mesaj")]
        public string MessageBody { get; set; } = string.Empty;

        [Range(1, int.MaxValue, ErrorMessage = "Geçerli bir kategori seçiniz.")]
        [Display(Name = "Kategori")]
        public int? CategoryId { get; set; }

        public List<SelectListItem> Categories { get; set; } = new();
    }
}