using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

namespace MYAcademy_IdentityEmailProject.Entities
{
    public class AppUser : IdentityUser
    {
        // Kullanıcı profil bilgileri
        public string? Name { get; set; }

        public string? Surname { get; set; }

        public string? Description { get; set; }

        public string? ImageUrl { get; set; }


        // E-posta doğrulama bilgileri

        // Eski doğrulama kodu alanı
        // Geçiş sürecinde geçici olarak korunuyor.
        public int? ValidCode { get; set; }

        [MaxLength(64)]
        public string? ValidCodeHash { get; set; }

        public DateTime? ValidCodeExpireDate { get; set; }

        public int ValidCodeFailedAttempts { get; set; } = 0;

        public DateTime? ValidCodeLastSentDate { get; set; }


        // Navigation Properties
        public List<Message> SentMessages { get; set; } = new();

        public List<Message> ReceivedMessages { get; set; } = new();

        public List<MessageUserState> MessageStates { get; set; } = new();
    }
}