using ImageMagick;

namespace GymMarket.Api.Tests;

public static class TestImages
{
    public static byte[] Png(int width, int height)
    {
        using var image = new MagickImage(MagickColors.CornflowerBlue, (uint)width, (uint)height);
        image.Format = MagickFormat.Png;
        return image.ToByteArray();
    }

    public static byte[] Gif(int width, int height, int frames)
    {
        using var collection = new MagickImageCollection();
        for (var i = 0; i < frames; i++)
        {
            var frame = new MagickImage(i % 2 == 0 ? MagickColors.Red : MagickColors.Blue, (uint)width, (uint)height);
            frame.AnimationDelay = 10;
            collection.Add(frame);
        }
        return collection.ToByteArray(MagickFormat.Gif);
    }

    public static byte[] JpegWithExif(int width, int height, ushort orientation)
    {
        using var image = new MagickImage(MagickColors.Green, (uint)width, (uint)height);
        var exif = new ExifProfile();
        exif.SetValue(ExifTag.Orientation, orientation);
        exif.SetValue(ExifTag.GPSLatitudeRef, "N");
        image.SetProfile(exif);
        image.Orientation = (Orientation)orientation;
        image.Format = MagickFormat.Jpeg;
        return image.ToByteArray();
    }

    public static (int W, int H) Size(byte[] data)
    {
        var info = new MagickImageInfo(data);
        return ((int)info.Width, (int)info.Height);
    }
}
