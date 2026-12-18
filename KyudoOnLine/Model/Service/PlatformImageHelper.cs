using Microsoft.Maui.Graphics.Platform;
using SkiaSharp;

namespace KyudoOnLine.Services;

public static class PlatformImageHelper
{
    public static async Task<byte[]> CompressImageTo640Async(Stream imageStream)
    {
        // Załaduj obraz używając SkiaSharp
        using var original = SKBitmap.Decode(imageStream);

        if (original == null)
            throw new Exception("Nie udało się załadować obrazu");

        int targetSize = 640;
        int width = original.Width;
        int height = original.Height;

        // Oblicz nowe wymiary zachowując proporcje
        float scale = Math.Min((float)targetSize / width, (float)targetSize / height);
        int newWidth = (int)(width * scale);
        int newHeight = (int)(height * scale);

        // Zmień rozmiar obrazu
        using var resized = original.Resize(new SKImageInfo(newWidth, newHeight), SKFilterQuality.High);

        if (resized == null)
            throw new Exception("Nie udało się zmienić rozmiaru obrazu");

        // Konwertuj do JPG z kompresją
        using var image = SKImage.FromBitmap(resized);
        using var data = image.Encode(SKEncodedImageFormat.Jpeg, 85); // 85% jakości

        return data.ToArray();
    }

   
}