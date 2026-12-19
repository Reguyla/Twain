using System.Reflection;

namespace Twain.Core.Controls;

/// <summary>
/// Provides application and assembly information used by About dialogs.
/// </summary>
public static class AboutInformation
{
    /// <summary>
    /// Builds the detailed information displayed by About dialogs.
    /// </summary>
    /// <param name="assembly">
    /// The assembly whose description is included.
    /// </param>
    /// <returns>
    /// The assembly description and GPL licensing notice.
    /// </returns>
    public static string GetDetailedMessage(Assembly assembly)
    {
        ArgumentNullException.ThrowIfNull(assembly);

        string description =
            assembly.GetCustomAttribute<AssemblyDescriptionAttribute>()
                ?.Description ?? string.Empty;

        return
            description +
            Environment.NewLine +
            Environment.NewLine +
            Resources.GPL;
    }
}