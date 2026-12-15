using GymMarket.Application.Exceptions;
using GymMarket.Application.Interfaces;
using GymMarket.Application.Models;
using GymMarket.Application.Services;
using ImageMagick;

namespace GymMarket.Infrastructure.Services;

public sealed class ImageProcessor : IImageProcessor
{
    public const int MaxPhotoSide = 1600;
    public const int ThumbnailSide = 400;
    public const int JpegQuality = 85;

    // Rejects decompression bombs: a small file can declare a huge canvas.
    private const int MaxSourceSide = 16384;
    private const long MaxSourcePixels = 50_000_000;

    public byte[] ShrinkPhoto(byte[] data) => ToJpeg(data, MaxPhotoSide);

    public byte[] MakeThumbnail(byte[] data) => ToJpeg(data, ThumbnailSide);

    // Decodes the first frame (the one thumbnails use): the header alone does not catch a truncated file.
    public void EnsureReadable(byte[] data)
    {
        var settings = ReadSettings(data);
        ReadInfo(data, settings);
        try
        {
            using var image = new MagickImage(data, settings);
        }
        catch (MagickException ex)
        {
            throw new InvalidImageException("The image cannot be read.", ex);
        }
    }

    // Pins the decoder to the format found by magic bytes, so ImageMagick never sniffs
    // its way into coders such as SVG, MVG or MSL; only the first frame is decoded.
    private static MagickReadSettings ReadSettings(byte[] data) => new()
    {
        Format = ImageSignature.Detect(data) switch
        {
            ImageKind.Jpeg => MagickFormat.Jpeg,
            ImageKind.Png => MagickFormat.Png,
            ImageKind.WebP => MagickFormat.WebP,
            ImageKind.Heic => MagickFormat.Heic,
            ImageKind.Gif => MagickFormat.Gif,
            _ => throw new InvalidImageException("Unsupported image format."),
        },
        FrameIndex = 0,
        FrameCount = 1,
    };

    private static byte[] ToJpeg(byte[] data, int maxSide)
    {
        var settings = ReadSettings(data);
        ReadInfo(data, settings);
        try
        {
            using var image = new MagickImage(data, settings);
            image.AutoOrient();
            image.Strip();
            image.BackgroundColor = MagickColors.White;
            image.Alpha(AlphaAction.Remove);
            image.Resize(new MagickGeometry((uint)maxSide, (uint)maxSide) { Greater = true });
            image.Format = MagickFormat.Jpeg;
            image.Quality = JpegQuality;
            return image.ToByteArray();
        }
        catch (MagickException ex)
        {
            throw new InvalidImageException("The image cannot be read.", ex);
        }
    }

    private static void ReadInfo(byte[] data, MagickReadSettings settings)
    {
        try
        {
            var info = new MagickImageInfo(data, settings);
            if (info.Width > MaxSourceSide || info.Height > MaxSourceSide || (long)info.Width * info.Height > MaxSourcePixels)
                throw new InvalidImageException("The image is too large.");
        }
        catch (MagickException ex)
        {
            throw new InvalidImageException("The image cannot be read.", ex);
        }
    }
}
