namespace MYAcademy_IdentityEmailProject.Entities;
public class Notification
{
    public int Id { get; set; }
    public string UserId { get; set; } = "";
    public AppUser User { get; set; } = null!;
    public int MessageId { get; set; }
    public Message Message { get; set; } = null!;
    public bool IsRead { get; set; }
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
}
