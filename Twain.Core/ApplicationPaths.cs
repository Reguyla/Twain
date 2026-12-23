/*

This program is free software; you can redistribute it and/or modify
it under the terms of the GNU General Public License as published by
the Free Software Foundation; either version 2 of the License, or
(at your option) any later version.

This program is distributed in the hope that it will be useful,
but WITHOUT ANY WARRANTY; without even the implied warranty of
MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE.  See the
GNU General Public License for more details.

You should have received a copy of the GNU General Public License
along with this program; if not, write to the Free Software
Foundation, Inc., 51 Franklin St, Fifth Floor, Boston, MA  02110-1301  USA

 */

namespace Twain.Core;

using System;
using System.IO;

/// <summary>
/// Provides centralized application data and storage paths for Twain.
/// </summary>
/// <remarks>
/// Persistent user data is stored independently of the application
/// installation directory so that preferences, caches, and diagnostic
/// information can survive application updates and uninstallation.
/// </remarks>
public static class ApplicationPaths
{
    private static string mUserData;

    /// <summary>
    /// Gets the directory used for persistent local diagnostic information.
    /// </summary>
    public static string DiagnosticsDirectory =>
        Path.Combine(UserData, "Diagnostics");

    /// <summary>
    /// Gets the path of the local diagnostic event log.
    /// </summary>
    public static string DiagnosticsLogFile =>
        Path.Combine(DiagnosticsDirectory, "diagnostics.jsonl");

    /// <summary>
    /// Gets the path of the persistent application appearance settings.
    /// </summary>
    public static string AppearanceSettingsFile =>
        Path.Combine(UserData, "appearance.json");

    /// <summary>
    /// Gets the path of the persistent user profile metadata file.
    /// </summary>
    /// <remarks>
    /// This file must not contain passwords or other authentication
    /// secrets.
    /// </remarks>
    public static string ProfilesFile =>
        Path.Combine(UserData, "profiles.json");

    /// <summary>
    /// Gets the path of the user profile metadata recovery backup.
    /// </summary>
    public static string ProfilesBackupFile =>
        ProfilesFile + ".bak";

    /// <summary>
    /// Gets the persistent application data directory for the current user.
    /// </summary>
    /// <remarks>
    /// This directory is separate from the Velopack-managed installation
    /// directory and is not intended to be removed during uninstallation.
    /// </remarks>
    public static string UserData
    {
        get
        {
            if (mUserData != null)
                return mUserData;

            string directory = Path.Combine(
                Environment.GetFolderPath(
                    Environment.SpecialFolder.LocalApplicationData),
                "TwainData");

            Directory.CreateDirectory(directory);

            mUserData = directory;

            return mUserData;
        }
    }
}