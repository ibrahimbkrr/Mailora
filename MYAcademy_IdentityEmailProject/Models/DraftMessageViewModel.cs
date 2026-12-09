using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace MYAcademy_IdentityEmailProject.Models
{
    public class DraftMessageViewModel
    {
        public int? Id { get; set; }

        [StringLength(256)]
        public string? ReceiverEmail { get; set; }

        [StringLength(250)]
        public string? Subject { get; set; }

        [StringLength(20000)]
        public string? MessageBody { get; set; }

        public int? CategoryId { get; set; }

        public List<SelectListItem> Categories { get; set; }
            = new();
    }
}