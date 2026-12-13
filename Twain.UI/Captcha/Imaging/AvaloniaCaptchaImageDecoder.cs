using Avalonia.Media.Imaging;
using System.IO;

namespace Twain.UI.Captcha.Imaging;

/// <summary>
/// Decodes CAPTCHA images into Avalonia bitmaps.
/// </summary>
public sealed class AvaloniaCaptchaImageDecoder
    : ICaptchaImageDecoder
{
    public Bitmap Decode(byte[] imageBytes)
    {
        ArgumentNullException.ThrowIfNull(imageBytes);

        using MemoryStream stream = new(imageBytes);

        return new Bitmap(stream);
    }
}