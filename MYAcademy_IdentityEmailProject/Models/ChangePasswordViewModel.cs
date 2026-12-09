using System.ComponentModel.DataAnnotations;

namespace MYAcademy_IdentityEmailProject.Models
{
    public class ChangePasswordViewModel
    {
        [Required(
            ErrorMessage = "Mevcut şifrenizi giriniz.")]
        [StringLength(128)]
        [DataType(DataType.Password)]
        [Display(Name = "Mevcut Şifre")]
        public string CurrentPassword { get; set; } = string.Empty;


        [Required(
            ErrorMessage = "Yeni şifrenizi giriniz.")]
        [StringLength(
            128,
            MinimumLength = 8,
            ErrorMessage = "Şifreniz en az 8 karakter olmalıdır.")]
        [DataType(DataType.Password)]
        [Display(Name = "Yeni Şifre")]
        public string NewPassword { get; set; } = string.Empty;


        [Required(
            ErrorMessage = "Yeni şifrenizi tekrar giriniz.")]
        [StringLength(128)]
        [DataType(DataType.Password)]
        [Compare(
            nameof(NewPassword),
            ErrorMessage = "Şifreler birbiriyle eşleşmiyor.")]
        [Display(Name = "Yeni Şifre Tekrarı")]
        public string NewPasswordConfirm { get; set; } = string.Empty;
    }
}