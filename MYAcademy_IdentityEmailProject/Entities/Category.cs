using System.ComponentModel.DataAnnotations;

namespace MYAcademy_IdentityEmailProject.Entities
{
    public class Category
    {
        public int CategoryId { get; set; }

        [Required(ErrorMessage = "Kategori adı boş bırakılamaz.")]
        [MaxLength(100)]
        public string CategoryName { get; set; } = string.Empty;

        public List<Message> Messages { get; set; } = new();
    }
}