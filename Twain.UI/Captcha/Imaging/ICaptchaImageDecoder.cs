using Avalonia.Media.Imaging;

namespace Twain.UI.Captcha.Imaging;

/// <summary>
/// Decodes CAPTCHA image data for presentation in the UI.
/// </summary>
public interface ICaptchaImageDecoder
{
    Bitmap Decode(byte[] imageBytes);
}