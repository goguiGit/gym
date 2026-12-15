using GymMarket.Application.Exceptions;
using GymMarket.Application.Interfaces;
using GymMarket.Application.Models;
using GymMarket.Application.Services;
using GymMarket.Infrastructure.Services;
using ImageMagick;
using Shouldly;

namespace GymMarket.Api.Tests;

public class ImageProcessorTests
{
    private readonly ImageProcessor images = new();

    public static TheoryData<byte[], ImageKind?> Headers => new()
    {
        { [0xFF, 0xD8, 0xFF, 0xE0, 0, 0, 0, 0, 0, 0, 0, 0], ImageKind.Jpeg },
        { [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0, 0, 0], ImageKind.Png },
        { "GIF89a\0\0\0\0\0\0"u8.ToArray(), ImageKind.Gif },
        { "GIF87a\0\0\0\0\0\0"u8.ToArray(), ImageKind.Gif },
        { "RIFF\0\0\0\0WEBP"u8.ToArray(), ImageKind.WebP },
        { "\0\0\0\u0018ftypheic"u8.ToArray(), ImageKind.Heic },
        { "\0\0\0\u0018ftypmif1"u8.ToArray(), ImageKind.Heic },
        { "\0\0\0\u0018ftypisom"u8.ToArray(), null },
        { "hello"u8.ToArray(), null },
    };

    [Theory, MemberData(nameof(Headers))]
    public void Detect_recognizes_formats_by_magic_bytes(byte[] header, ImageKind? expected) =>
        ImageSignature.Detect(header).ShouldBe(expected);

    [Fact]
    public void ShrinkPhoto_caps_longest_side_at_1600_and_returns_jpeg()
    {
        var result = images.ShrinkPhoto(TestImages.Png(3000, 2000));

        ImageSignature.Detect(result).ShouldBe(ImageKind.Jpeg);
        TestImages.Size(result).ShouldBe((1600, 1067));
    }

    [Fact]
    public void ShrinkPhoto_does_not_upscale()
    {
        var result = images.ShrinkPhoto(TestImages.Png(800, 600));

        TestImages.Size(result).ShouldBe((800, 600));
    }

    [Fact]
    public void ShrinkPhoto_applies_orientation_and_strips_metadata()
    {
        var result = images.ShrinkPhoto(TestImages.JpegWithExif(200, 100, orientation: 6));

        TestImages.Size(result).ShouldBe((100, 200));
        using var stored = new MagickImage(result);
        stored.GetExifProfile().ShouldBeNull();
    }

    [Fact]
    public void ShrinkPhoto_rejects_corrupt_data()
    {
        var corrupt = new byte[] { 0xFF, 0xD8, 0xFF }.Concat(Enumerable.Repeat((byte)0x42, 500)).ToArray();

        Should.Throw<InvalidImageException>(() => images.ShrinkPhoto(corrupt));
    }

    [Fact]
    public void ShrinkPhoto_rejects_a_canvas_wider_than_16384px() =>
        Should.Throw<InvalidImageException>(() => images.ShrinkPhoto(TestImages.Png(20000, 1)));

    [Fact]
    public void ShrinkPhoto_rejects_a_format_it_does_not_detect()
    {
        var svg = "<svg xmlns='http://www.w3.org/2000/svg' width='10' height='10'><rect width='10' height='10'/></svg>"u8.ToArray();

        Should.Throw<InvalidImageException>(() => images.ShrinkPhoto(svg));
    }

    [Fact]
    public void ShrinkPhoto_rejects_more_than_50_megapixels() =>
        Should.Throw<InvalidImageException>(() => images.ShrinkPhoto(TestImages.Png(10000, 5100)));

    [Fact]
    public void Thumbnail_of_a_gif_is_a_400px_jpeg_of_the_first_frame()
    {
        var result = images.MakeThumbnail(TestImages.Gif(800, 800, frames: 2));

        ImageSignature.Detect(result).ShouldBe(ImageKind.Jpeg);
        TestImages.Size(result).ShouldBe((400, 400));
    }

    [Fact]
    public void Refresh_prefers_first_photo_then_gif()
    {
        var exercise = new Exercise { Name = "Sentadilla", Language = "es" };
        exercise.Media.Add(TestData.Media(MediaKind.Photo, sortOrder: 1, content: TestImages.Png(100, 50)));
        exercise.Media.Add(TestData.Media(MediaKind.Photo, sortOrder: 0, content: TestImages.Png(50, 100)));
        exercise.Media.Add(TestData.Media(MediaKind.Gif, content: TestImages.Gif(80, 80, frames: 2)));
        var thumbnails = new ThumbnailUpdater(images);

        thumbnails.Refresh(exercise);
        TestImages.Size(exercise.Media.Single(m => m.Kind == MediaKind.Thumbnail).Content).ShouldBe((50, 100));

        exercise.Media.RemoveAll(m => m.Kind == MediaKind.Photo);
        thumbnails.Refresh(exercise);
        TestImages.Size(exercise.Media.Single(m => m.Kind == MediaKind.Thumbnail).Content).ShouldBe((80, 80));
    }
}
