using System.Text;
using MYAcademy_IdentityEmailProject.Entities;
using SkiaSharp;

namespace MYAcademy_IdentityEmailProject.Services;

public class AttachmentValidationException(string message) : InvalidOperationException(message) { }

public class AttachmentService
{
    public const long MaxFileSize = 10 * 1024 * 1024;
    public const long MaxTotalSize = 15 * 1024 * 1024;
    public const int MaxCount = 5;
    private readonly string _root;
    private readonly ILogger<AttachmentService> _logger;
    public AttachmentService(StoragePaths paths, ILogger<AttachmentService> logger)
    {
        _root = paths.AttachmentsPath;
        _logger = logger;
    }
    public string GetPath(string storageName)
    {
        if (!Guid.TryParseExact(storageName, "N", out _))
            throw new AttachmentValidationException("Geçersiz depolama adı.");
        return Path.Combine(_root, storageName);
    }
    public void Delete(IEnumerable<MessageAttachment> files)
    {
        foreach (var file in files)
        {
            try { File.Delete(GetPath(file.StorageName)); }
            catch (IOException) { _logger.LogWarning("Dosya temizliği ertelendi."); }
            catch (UnauthorizedAccessException) { _logger.LogWarning("Dosya temizliği için depolama izni gerekli."); }
        }
    }
    public async Task<List<MessageAttachment>> StoreAsync(List<IFormFile> files, IEnumerable<MessageAttachment> retained,
        IEnumerable<MessageAttachment>? copies = null)
    {
        var old = retained.ToList();
        var copy = copies?.ToList() ?? new();
        if (files.Count + old.Count + copy.Count > MaxCount ||
            files.Sum(f => f.Length) + old.Sum(f => f.Size) + copy.Sum(f => f.Size) > MaxTotalSize)
            throw new AttachmentValidationException("En fazla 5 dosya ve toplam 15 MB ekleyebilirsiniz.");
        var created = new List<MessageAttachment>();
        Directory.CreateDirectory(_root);
        try
        {
            foreach (var file in files)
            {
                if (file.Length <= 0 || file.Length > MaxFileSize)
                    throw new AttachmentValidationException("Her dosya 0 bayttan büyük ve en fazla 10 MB olmalıdır.");
                var name = Path.GetFileName(file.FileName.Replace('\\', '/'));
                if (name.Length > 180 || name.Any(char.IsControl) || string.IsNullOrWhiteSpace(name))
                    throw new AttachmentValidationException("Dosya adı geçersiz veya çok uzun.");
                var extension = Path.GetExtension(name).ToLowerInvariant();
                if (extension is not (".pdf" or ".png" or ".jpg" or ".jpeg" or ".txt" or ".csv"))
                    throw new AttachmentValidationException("İzin verilen türler: PDF, PNG, JPG, TXT ve CSV.");
                using var buffer = new MemoryStream();
                await using (var input = file.OpenReadStream())
                {
                    var block = new byte[81920];
                    int count;
                    while ((count = await input.ReadAsync(block)) > 0)
                    {
                        if (buffer.Length + count > MaxFileSize) throw new AttachmentValidationException("Dosya 10 MB sınırını aşıyor.");
                        await buffer.WriteAsync(block.AsMemory(0, count));
                    }
                }
                if (buffer.Length != file.Length) throw new AttachmentValidationException("Dosya boyutu doğrulanamadı.");
                var bytes = buffer.ToArray();
                var type = ValidateContent(extension, bytes);
                var attachment = new MessageAttachment { FileName = name, ContentType = type,
                    Size = bytes.Length, StorageName = Guid.NewGuid().ToString("N") };
                created.Add(attachment);
                await File.WriteAllBytesAsync(GetPath(attachment.StorageName), bytes);
            }
            foreach (var source in copy)
            {
                var attachment = new MessageAttachment { FileName = source.FileName, ContentType = source.ContentType,
                    Size = source.Size, StorageName = Guid.NewGuid().ToString("N") };
                created.Add(attachment);
                File.Copy(GetPath(source.StorageName), GetPath(attachment.StorageName));
                File.SetLastWriteTimeUtc(GetPath(attachment.StorageName), DateTime.UtcNow);
            }
            return created;
        }
        catch { Delete(created); throw; }
    }
    private static string ValidateContent(string ext, byte[] bytes)
    {
        if (ext is ".png" or ".jpg" or ".jpeg")
        {
            try
            {
                using var decoded = ImageDecoder.DecodeFirstFrame(bytes, int.MaxValue, 40_000_000,
                    ext == ".png" ? SKEncodedImageFormat.Png : SKEncodedImageFormat.Jpeg);
            }
            catch (InvalidDataException) { throw new AttachmentValidationException("Görsel biçimi, boyutları veya içeriği geçersiz."); }
            return ext == ".png" ? "image/png" : "image/jpeg";
        }
        if (ext == ".pdf")
        {
            if (!bytes.AsSpan().StartsWith("%PDF-"u8) ||
                !Encoding.Latin1.GetString(bytes.AsSpan(Math.Max(0, bytes.Length - 1024))).Contains("%%EOF"))
                throw new AttachmentValidationException("PDF içeriği geçersiz.");
            return "application/pdf";
        }
        try
        {
            var text = new UTF8Encoding(false, true).GetString(bytes);
            if (text.Any(c => char.IsControl(c) && c is not ('\r' or '\n' or '\t')))
                throw new AttachmentValidationException("Metin dosyasında geçersiz içerik var.");
        }
        catch (DecoderFallbackException) { throw new AttachmentValidationException("Metin dosyası UTF-8 olmalıdır."); }
        return ext == ".csv" ? "text/csv" : "text/plain";
    }
}
