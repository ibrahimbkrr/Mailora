using System.ComponentModel.DataAnnotations;

namespace MYAcademy_IdentityEmailProject.Models
{
    public class ResetPasswordViewModel
    {
        [Required]
        public string UserId { get; set; } = string.Empty;


        [Required]
        [StringLength(4096)]
        public string Token { get; set; } = string.Empty;


        [Required(
            ErrorMessage = "Yeni şifre boş bırakılamaz.")]
        [StringLength(
            128,
            MinimumLength = 8,
            ErrorMessage = "Şifreniz en az 8 karakter olmalıdır.")]
        [DataType(DataType.Password)]
        [Display(Name = "Yeni Şifre")]
        public string Password { get; set; } = string.Empty;


        [Required(
            ErrorMessage = "Şifre tekrarı boş bırakılamaz.")]
        [DataType(DataType.Password)]
        [StringLength(128)]
        [Compare(
            nameof(Password),
            ErrorMessage = "Şifreler birbiriyle eşleşmiyor.")]
        [Display(Name = "Yeni Şifre Tekrarı")]
        public string PasswordConfirm { get; set; } = string.Empty;
    }
}