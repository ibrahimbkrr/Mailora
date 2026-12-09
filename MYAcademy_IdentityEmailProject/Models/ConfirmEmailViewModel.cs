using System.ComponentModel.DataAnnotations;

namespace MYAcademy_IdentityEmailProject.Models
{
    public class ConfirmEmailViewModel
    {
        [Required(
            ErrorMessage = "E-posta adresi boş bırakılamaz.")]
        [EmailAddress(
            ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
        [StringLength(256)]
        [Display(Name = "E-posta Adresi")]
        public string Email { get; set; } = string.Empty;


        [Required(
            ErrorMessage = "Doğrulama kodu boş bırakılamaz.")]
        [StringLength(
            6,
            MinimumLength = 6,
            ErrorMessage = "Doğrulama kodu 6 haneli olmalıdır.")]
        [RegularExpression(
            @"^[0-9]{6}$",
            ErrorMessage = "Doğrulama kodu yalnızca rakamlardan oluşmalıdır.")]
        [Display(Name = "Doğrulama Kodu")]
        public string ConfirmCode { get; set; } = string.Empty;


        // Sayaç bilgileri

        public bool ShowTimers { get; set; }

        public long? CodeExpiresAt { get; set; }

        public long? ResendAvailableAt { get; set; }

        public int CodeLifetimeSeconds { get; set; }
    }
}