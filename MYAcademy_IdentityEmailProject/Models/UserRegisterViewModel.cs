using System.ComponentModel.DataAnnotations;

namespace MYAcademy_IdentityEmailProject.Models
{
    public class UserRegisterViewModel
    {
        [Required(ErrorMessage = "Ad alanı boş bırakılamaz.")]
        [StringLength(50, MinimumLength = 2,
            ErrorMessage = "Ad 2 ile 50 karakter arasında olmalıdır.")]
        [Display(Name = "Ad")]
        public string Name { get; set; } = string.Empty;


        [Required(ErrorMessage = "Soyad alanı boş bırakılamaz.")]
        [StringLength(50, MinimumLength = 2,
            ErrorMessage = "Soyad 2 ile 50 karakter arasında olmalıdır.")]
        [Display(Name = "Soyad")]
        public string Surname { get; set; } = string.Empty;


        [Required(ErrorMessage = "E-posta adresi boş bırakılamaz.")]
        [EmailAddress(ErrorMessage = "Geçerli bir e-posta adresi giriniz.")]
        [StringLength(256,
            ErrorMessage = "E-posta en fazla 256 karakter olabilir.")]
        [Display(Name = "E-posta Adresi")]
        public string Email { get; set; } = string.Empty;


        [Required(ErrorMessage = "Kullanıcı adı boş bırakılamaz.")]
        [StringLength(30, MinimumLength = 3,
            ErrorMessage = "Kullanıcı adı 3 ile 30 karakter arasında olmalıdır.")]
        [RegularExpression(
            @"^[a-zA-Z0-9](?:[a-zA-Z0-9._-]*[a-zA-Z0-9])?$",
            ErrorMessage = "Geçerli bir kullanıcı adı giriniz.")]
        [Display(Name = "Kullanıcı Adı")]
        public string Username { get; set; } = string.Empty;


        [Required(ErrorMessage = "Şifre alanı boş bırakılamaz.")]
        [StringLength(128, MinimumLength = 8,
            ErrorMessage = "Şifre 8 ile 128 karakter arasında olmalıdır.")]
        [DataType(DataType.Password)]
        [Display(Name = "Şifre")]
        public string Password { get; set; } = string.Empty;


        [Required(ErrorMessage = "Şifre tekrar alanı boş bırakılamaz.")]
        [DataType(DataType.Password)]
        [Compare(nameof(Password),
            ErrorMessage = "Girdiğiniz şifreler eşleşmiyor.")]
        [Display(Name = "Şifre Tekrar")]
        public string PasswordConfirm { get; set; } = string.Empty;


        [Range(typeof(bool), "true", "true",
            ErrorMessage = "Devam etmek için gizlilik ve kullanım bilgilerini kabul etmelisiniz.")]
        public bool AcceptTerms { get; set; }
    }
}