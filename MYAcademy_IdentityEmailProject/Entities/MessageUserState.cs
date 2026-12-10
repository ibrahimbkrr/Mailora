namespace MYAcademy_IdentityEmailProject.Entities
{
    public class MessageUserState
    {
        public int Id { get; set; }

        // Mesaj ilişkisi
        public int MessageId { get; set; }

        public Message Message { get; set; } = null!;

        // Kullanıcı ilişkisi
        public string UserId { get; set; } = string.Empty;

        public AppUser User { get; set; } = null!;

        // Kullanıcıya özel mesaj durumları
        public bool IsRead { get; set; }

        public bool IsFavorite { get; set; }

        public bool IsArchived { get; set; }

        public bool IsDeleted { get; set; }

        public bool IsPermanentlyDeleted { get; set; }

        public DateTime? DeletedDate { get; set; }
    }
}