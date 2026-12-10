using SkiaSharp;

namespace MYAcademy_IdentityEmailProject.Services;

internal static class ImageDecoder
{
    // Caller owns the returned bitmap. Inspect headers before allocating pixel memory.
    public static SKBitmap DecodeFirstFrame(byte[] bytes, int maxDimension, long maxPixels,
        params SKEncodedImageFormat[] allowedFormats)
    {
        using var data = SKData.CreateCopy(bytes);
        using var codec = SKCodec.Create(data);
        if (codec == null || !allowedFormats.Contains(codec.EncodedFormat))
            throw new InvalidDataException("Görsel biçimi geçersiz.");

        var source = codec.Info;
        using var sourceColorSpace = source.ColorSpace;
        if (source.Width <= 0 || source.Height <= 0 ||
            source.Width > maxDimension || source.Height > maxDimension ||
            (long)source.Width * source.Height > maxPixels)
            throw new InvalidDataException("Görsel boyutları geçersiz.");

        var info = new SKImageInfo(source.Width, source.Height, SKColorType.Rgba8888, SKAlphaType.Premul);
        var bitmap = new SKBitmap();
        try
        {
            if (!bitmap.TryAllocPixels(info))
                throw new InvalidDataException("Görsel işlenemedi.");
            // Preserve the previous first-frame policy; never decode an entire animation.
            var result = codec.GetPixels(info, bitmap.GetPixels(), bitmap.RowBytes, new SKCodecOptions(0));
            // Partial/incomplete decodes must not be treated as valid uploads.
            if (result != SKCodecResult.Success)
                throw new InvalidDataException("Görsel içeriği bozuk veya eksik.");
            return bitmap;
        }
        catch
        {
            bitmap.Dispose();
            throw;
        }
    }
}
