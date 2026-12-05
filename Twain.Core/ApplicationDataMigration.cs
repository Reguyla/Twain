using System.Diagnostics;

namespace Twain.Core;

/// <summary>
/// Migrates persistent user data from the former application
/// directory to the dedicated Twain user data directory.
/// </summary>
public static class ApplicationDataMigration
{
    private const string MigrationMarkerFileName =
        ".migration-v1-complete";

    /// <summary>
    /// Migrates persistent user data from the former application
    /// directory to the dedicated Twain user data directory.
    /// </summary>
    public static void Migrate()
    {
        try
        {
            string sourceDirectory = Path.Combine(
                Environment.GetFolderPath(
                    Environment.SpecialFolder.LocalApplicationData),
                "Twain");

            string destinationDirectory =
                ApplicationPaths.UserData;

            Migrate(sourceDirectory, destinationDirectory);
        }
        catch (Exception ex)
        {
            // Data migration must never prevent Twain from starting.
            Debug.WriteLine(
                $"Unable to migrate Twain application data: {ex}");
        }
    }

    /// <summary>
    /// Migrates known persistent user data between the supplied
    /// directories without overwriting existing destination files.
    /// </summary>
    /// <param name="sourceDirectory">
    /// The former application data directory.
    /// </param>
    /// <param name="destinationDirectory">
    /// The dedicated persistent user data directory.
    /// </param>
    public static void Migrate(
        string sourceDirectory,
        string destinationDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(sourceDirectory);
        ArgumentException.ThrowIfNullOrWhiteSpace(destinationDirectory);

        Directory.CreateDirectory(destinationDirectory);

        string migrationMarker = Path.Combine(
            destinationDirectory,
            MigrationMarkerFileName);

        if (File.Exists(migrationMarker))
        {
            return;
        }

        if (Directory.Exists(sourceDirectory))
        {
            CopyFileIfMissing(
                sourceDirectory,
                destinationDirectory,
                "appearance.json");

            CopyFileIfMissing(
                sourceDirectory,
                destinationDirectory,
                "ObjectCache.xml");

            CopyFileIfMissing(
                sourceDirectory,
                destinationDirectory,
                "Default.xml");

            MigrateDiagnostics(
                sourceDirectory,
                destinationDirectory);
        }

        CreateMigrationMarker(migrationMarker);
    }

    /// <summary>
    /// Creates the migration completion marker without overwriting
    /// a marker created by another migration attempt.
    /// </summary>
    private static void CreateMigrationMarker(string migrationMarker)
    {
        if (File.Exists(migrationMarker))
        {
            return;
        }

        string temporaryFile =
            $"{migrationMarker}.{Guid.NewGuid():N}.tmp";

        try
        {
            File.WriteAllText(
                temporaryFile,
                DateTimeOffset.UtcNow.ToString("O"));

            try
            {
                File.Move(
                    temporaryFile,
                    migrationMarker,
                    overwrite: false);
            }
            catch (IOException) when (File.Exists(migrationMarker))
            {
                // Another migration attempt has already
                // successfully created the completion marker.
            }
        }
        finally
        {
            try
            {
                File.Delete(temporaryFile);
            }
            catch (Exception ex)
            {
                Debug.WriteLine(
                    $"Unable to remove temporary migration marker: {ex}");
            }
        }
    }

    /// <summary>
    /// Copies a known user data file when the source exists
    /// and the destination does not.
    /// </summary>
    private static void CopyFileIfMissing(
        string sourceDirectory,
        string destinationDirectory,
        string fileName)
    {
        string sourceFile = Path.Combine(
            sourceDirectory,
            fileName);

        string destinationFile = Path.Combine(
            destinationDirectory,
            fileName);

        if (!File.Exists(sourceFile) ||
            File.Exists(destinationFile))
        {
            return;
        }

        Directory.CreateDirectory(destinationDirectory);

        string temporaryFile = Path.Combine(
            destinationDirectory,
            $"{fileName}.{Guid.NewGuid():N}.tmp");

        try
        {
            File.Copy(
                sourceFile,
                temporaryFile,
                overwrite: false);

            try
            {
                File.Move(
                    temporaryFile,
                    destinationFile,
                    overwrite: false);
            }
            catch (IOException) when (File.Exists(destinationFile))
            {
                // Another migration attempt has already created
                // the destination file. Preserve that file.
            }
        }
        finally
        {
            try
            {
                File.Delete(temporaryFile);
            }
            catch (Exception ex)
            {
                Debug.WriteLine(
                    $"Unable to remove temporary migration file: {ex}");
            }
        }
    }

    /// <summary>
    /// Migrates existing Twain diagnostic logs and exception reports.
    /// </summary>
    private static void MigrateDiagnostics(
        string sourceDirectory,
        string destinationDirectory)
    {
        string sourceDiagnostics = Path.Combine(
            sourceDirectory,
            "Diagnostics");

        string destinationDiagnostics = Path.Combine(
            destinationDirectory,
            "Diagnostics");

        if (!Directory.Exists(sourceDiagnostics))
        {
            return;
        }

        CopyFileIfMissing(
            sourceDiagnostics,
            destinationDiagnostics,
            "diagnostics.jsonl");

        foreach (string reportFile in Directory.EnumerateFiles(
            sourceDiagnostics,
            "error-*.txt",
            SearchOption.TopDirectoryOnly))
        {
            CopyFileIfMissing(
                sourceDiagnostics,
                destinationDiagnostics,
                Path.GetFileName(reportFile));
        }
    }
}