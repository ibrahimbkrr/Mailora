namespace MYAcademy_IdentityEmailProject.Entities;
public class MessageAttachment
{
    public int Id { get; set; }
    public int MessageId { get; set; }
    public Message Message { get; set; } = null!;
    public string FileName { get; set; } = "";
    public string StorageName { get; set; } = "";
    public string ContentType { get; set; } = "";
    public long Size { get; set; }
    public DateTime CreatedDate { get; set; } = DateTime.UtcNow;
}
