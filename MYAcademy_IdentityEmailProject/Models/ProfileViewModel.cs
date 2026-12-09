using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ModelBinding;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace MYAcademy_IdentityEmailProject.Models;

public class ProfileViewModel
{
    [Required(ErrorMessage = "Ad alanı boş bırakılamaz.")]
    [StringLength(50, MinimumLength = 2, ErrorMessage = "Ad 2-50 karakter arasında olmalıdır.")]
    [Display(Name = "Ad")]
    public string Name { get; set; } = string.Empty;
    [Required(ErrorMessage = "Soyad alanı boş bırakılamaz.")]
    [StringLength(50, MinimumLength = 2, ErrorMessage = "Soyad 2-50 karakter arasında olmalıdır.")]
    [Display(Name = "Soyad")]
    public string Surname { get; set; } = string.Empty;
    [StringLength(500, ErrorMessage = "Açıklama en fazla 500 karakter olabilir.")]
    [Display(Name = "Hakkımda")]
    public string? Description { get; set; }
    [BindNever, ValidateNever] public string Username { get; set; } = string.Empty;
    [BindNever, ValidateNever] public string Email { get; set; } = string.Empty;
    [BindNever, ValidateNever] public bool EmailConfirmed { get; set; }
    [BindNever, ValidateNever] public string? ImageUrl { get; set; }
    [BindNever, ValidateNever] public string Initials { get; set; } = string.Empty;
    [Display(Name = "Profil Fotoğrafı")]
    public IFormFile? ProfileImage { get; set; }
}
