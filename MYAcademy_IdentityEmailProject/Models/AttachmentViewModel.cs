namespace MYAcademy_IdentityEmailProject.Models;
public class AttachmentViewModel
{
    public int Id { get; set; }
    public bool IsRemoved { get; set; }
    public string FileName { get; set; } = "";
    public long Size { get; set; }
    public string Icon => Path.GetExtension(FileName).ToLowerInvariant() switch
    {
        ".pdf" => "bi-file-earmark-pdf", ".png" or ".jpg" or ".jpeg" => "bi-file-earmark-image",
        _ => "bi-file-earmark-text"
    };
}
public class RecipientViewModel
{
    public string Email { get; set; } = "";
    public string Kind { get; set; } = "";
    public string? Status { get; set; }
}
