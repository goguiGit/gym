using System.Text;

namespace GymMarket.Application.Services;

// Reads the format from the file's first bytes: the file name and content type are only the sender's word.
public static class ImageSignature
{
    private static readonly string[] HeicBrands = ["heic", "heix", "hevc", "hevx", "mif1", "msf1"];

    public static ImageKind? Detect(ReadOnlySpan<byte> header)
    {
        if (header.StartsWith((ReadOnlySpan<byte>)[0xFF, 0xD8, 0xFF])) return ImageKind.Jpeg;
        if (header.StartsWith((ReadOnlySpan<byte>)[0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A])) return ImageKind.Png;
        if (header.StartsWith("GIF87a"u8) || header.StartsWith("GIF89a"u8)) return ImageKind.Gif;
        if (header.Length < 12) return null;
        if (header.StartsWith("RIFF"u8) && header[8..12].SequenceEqual("WEBP"u8)) return ImageKind.WebP;
        if (header[4..8].SequenceEqual("ftyp"u8) && HeicBrands.Contains(Encoding.ASCII.GetString(header[8..12])))
            return ImageKind.Heic;
        return null;
    }
}
