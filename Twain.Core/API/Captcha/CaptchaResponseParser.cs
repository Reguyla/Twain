
using System.Xml;

namespace Twain.Core.API.Captcha;

/// <summary>
/// Extracts CAPTCHA challenge information from MediaWiki API responses.
/// </summary>
public static class CaptchaResponseParser
{
    /// <summary>
    /// Extracts a CAPTCHA challenge from an XML API action response.
    /// </summary>
    /// <param name="actionElement">
    /// The XML element containing the API action response.
    /// </param>
    /// <returns>
    /// The CAPTCHA challenge, or null when no challenge is present.
    /// </returns>
    public static CaptchaChallenge ParseXml(
        XmlElement actionElement)
    {
        ArgumentNullException.ThrowIfNull(actionElement);

        XmlNodeList captchaNodes =
            actionElement.GetElementsByTagName("captcha");

        if (captchaNodes.Count == 0)
            return null;

        if (captchaNodes[0] is not XmlElement captchaElement)
            return null;

        Dictionary<string, string> parameters =
            new(StringComparer.Ordinal);

        foreach (XmlAttribute attribute in captchaElement.Attributes)
        {
            parameters[attribute.Name] = attribute.Value;
        }

        return new CaptchaChallenge(parameters);
    }
}
