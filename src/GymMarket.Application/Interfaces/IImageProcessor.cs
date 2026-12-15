namespace GymMarket.Application.Interfaces;

// Every method throws InvalidImageException for data that is not a readable image of an accepted format.
public interface IImageProcessor
{
    byte[] ShrinkPhoto(byte[] data);

    byte[] MakeThumbnail(byte[] data);

    void EnsureReadable(byte[] data);
}
