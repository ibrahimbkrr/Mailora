using System.ComponentModel.DataAnnotations;

namespace MYAcademy_IdentityEmailProject.Models
{
    public class UserLoginViewModel
    {
        [Required(
            ErrorMessage = "Kullanıcı adı veya e-posta adresi boş bırakılamaz.")]
        [StringLength(256)]
        [Display(Name = "Kullanıcı Adı veya E-posta")]
        public string Username { get; set; } = string.Empty;


        [Required(
            ErrorMessage = "Şifre boş bırakılamaz.")]
        [StringLength(128)]
        [DataType(DataType.Password)]
        [Display(Name = "Şifre")]
        public string Password { get; set; } = string.Empty;


        [Display(Name = "Beni Hatırla")]
        public bool RememberMe { get; set; }
    }
}