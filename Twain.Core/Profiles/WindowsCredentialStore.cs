using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Runtime.Versioning;
using System.Security.Cryptography;

namespace Twain.Core.Profiles;

/// <summary>
/// Provides secure profile credential storage using
/// Windows Credential Manager.
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class WindowsCredentialStore : ICredentialStore
{
    private const string DefaultTargetPrefix = "Twain/Profile/";

    private readonly string _targetPrefix;

    private const uint CredentialTypeGeneric = 1;
    private const uint CredentialPersistLocalMachine = 2;

    private const int ErrorNotFound = 1168;

    private const int MaximumCredentialBlobSize = 2560;

    /// <summary>
    /// Initializes the Windows credential store using
    /// the default Twain credential namespace.
    /// </summary>
    public WindowsCredentialStore()
        : this(DefaultTargetPrefix)
    {
    }

    /// <summary>
    /// Initializes the Windows credential store using
    /// the specified credential namespace.
    /// </summary>
    /// <param name="targetPrefix">
    /// The prefix used to identify stored credentials.
    /// </param>
    internal WindowsCredentialStore(string targetPrefix)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(targetPrefix);

        _targetPrefix = targetPrefix;
    }

    /// <inheritdoc />
    public bool IsAvailable =>
        OperatingSystem.IsWindows();

    /// <inheritdoc />
    public bool HasPassword(Guid credentialId)
    {
        string targetName = GetTargetName(credentialId);

        if (!CredRead(
                targetName,
                CredentialTypeGeneric,
                0,
                out IntPtr credentialPointer))
        {
            int error = Marshal.GetLastWin32Error();

            if (error == ErrorNotFound)
                return false;

            throw new Win32Exception(error);
        }

        try
        {
            return true;
        }
        finally
        {
            CredFree(credentialPointer);
        }
    }

    /// <inheritdoc />
    public string? GetPassword(Guid credentialId)
    {
        string targetName = GetTargetName(credentialId);

        if (!CredRead(
                targetName,
                CredentialTypeGeneric,
                0,
                out IntPtr credentialPointer))
        {
            int error = Marshal.GetLastWin32Error();

            if (error == ErrorNotFound)
                return null;

            throw new Win32Exception(error);
        }

        try
        {
            NativeCredential credential =
                Marshal.PtrToStructure<NativeCredential>(
                    credentialPointer);

            if (credential.CredentialBlobSize == 0)
                return string.Empty;

            if (credential.CredentialBlob == IntPtr.Zero ||
                credential.CredentialBlobSize >
                    MaximumCredentialBlobSize ||
                credential.CredentialBlobSize % 2 != 0)
            {
                throw new InvalidOperationException(
                    "The stored credential contains invalid data.");
            }

            return Marshal.PtrToStringUni(
                credential.CredentialBlob,
                checked((int)credential.CredentialBlobSize / 2));
        }
        finally
        {
            CredFree(credentialPointer);
        }
    }

    /// <inheritdoc />
    public void SetPassword(
        Guid credentialId,
        string password)
    {
        string targetName = GetTargetName(credentialId);

        ArgumentException.ThrowIfNullOrEmpty(password);

        int byteCount =
            Encoding.Unicode.GetByteCount(password);

        if (byteCount > MaximumCredentialBlobSize)
        {
            throw new ArgumentException(
                "The password exceeds the Windows Credential " +
                "Manager storage limit.",
                nameof(password));
        }

        byte[] passwordBytes =
            Encoding.Unicode.GetBytes(password);

        IntPtr passwordPointer = IntPtr.Zero;

        try
        {
            passwordPointer =
                Marshal.AllocHGlobal(passwordBytes.Length);

            Marshal.Copy(
                passwordBytes,
                0,
                passwordPointer,
                passwordBytes.Length);

            NativeCredential credential = new()
            {
                Type = CredentialTypeGeneric,

                TargetName = targetName,

                CredentialBlobSize =
                    (uint)passwordBytes.Length,

                CredentialBlob = passwordPointer,

                Persist = CredentialPersistLocalMachine,

                UserName = credentialId.ToString("D")
            };

            if (!CredWrite(ref credential, 0))
            {
                throw new Win32Exception(
                    Marshal.GetLastWin32Error());
            }
        }
        finally
        {
            CryptographicOperations.ZeroMemory(
                passwordBytes);

            if (passwordPointer != IntPtr.Zero)
            {
                for (int i = 0; i < passwordBytes.Length; i++)
                {
                    Marshal.WriteByte(
                        passwordPointer,
                        i,
                        0);
                }

                Marshal.FreeHGlobal(passwordPointer);
            }
        }
    }

    /// <inheritdoc />
    public void DeletePassword(Guid credentialId)
    {
        string targetName = GetTargetName(credentialId);

        if (CredDelete(
                targetName,
                CredentialTypeGeneric,
                0))
        {
            return;
        }

        int error = Marshal.GetLastWin32Error();

        // Deleting an already absent credential is successful.
        if (error == ErrorNotFound)
            return;

        throw new Win32Exception(error);
    }

    /// <summary>
    /// Gets the Windows Credential Manager target name
    /// associated with the specified credential identifier.
    /// </summary>
    private string GetTargetName(Guid credentialId)
    {
        if (credentialId == Guid.Empty)
        {
            throw new ArgumentException(
                "The credential identifier cannot be empty.",
                nameof(credentialId));
        }

        return _targetPrefix +
            credentialId.ToString("D");
    }

    [StructLayout(
        LayoutKind.Sequential,
        CharSet = CharSet.Unicode)]
    private struct NativeCredential
    {
        public uint Flags;

        public uint Type;

        [MarshalAs(UnmanagedType.LPWStr)]
        public string? TargetName;

        [MarshalAs(UnmanagedType.LPWStr)]
        public string? Comment;

        public System.Runtime.InteropServices.ComTypes.FILETIME
            LastWritten;

        public uint CredentialBlobSize;

        public IntPtr CredentialBlob;

        public uint Persist;

        public uint AttributeCount;

        public IntPtr Attributes;

        [MarshalAs(UnmanagedType.LPWStr)]
        public string? TargetAlias;

        [MarshalAs(UnmanagedType.LPWStr)]
        public string? UserName;
    }

    [DllImport(
        "advapi32.dll",
        EntryPoint = "CredReadW",
        CharSet = CharSet.Unicode,
        SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CredRead(
        string targetName,
        uint type,
        uint flags,
        out IntPtr credential);

    [DllImport(
        "advapi32.dll",
        EntryPoint = "CredWriteW",
        CharSet = CharSet.Unicode,
        SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CredWrite(
        ref NativeCredential credential,
        uint flags);

    [DllImport(
        "advapi32.dll",
        EntryPoint = "CredDeleteW",
        CharSet = CharSet.Unicode,
        SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CredDelete(
        string targetName,
        uint type,
        uint flags);

    [DllImport("advapi32.dll")]
    private static extern void CredFree(
        IntPtr buffer);
}