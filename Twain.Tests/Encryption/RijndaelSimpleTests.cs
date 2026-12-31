using NUnit.Framework;
using Twain.Core.Encryption;

namespace Twain.Tests.Encryption;

/// <summary>
/// Verifies complete encryption and decryption of
/// legacy AWB-compatible encrypted values.
/// </summary>
[TestFixture]
public sealed class RijndaelSimpleTests
{
    private const string PassPhrase =
        "ExampleTestPassPhrase";

    private const string Salt =
        "ExampleTestSalt";

    private const string HashAlgorithm = "SHA1";

    private const int PasswordIterations = 2;

    private const string InitializationVector =
        "1234567890123456";

    private const int KeySize = 256;

    [TestCase(0)]
    [TestCase(1)]
    [TestCase(15)]
    [TestCase(16)]
    [TestCase(17)]
    [TestCase(20)]
    [TestCase(31)]
    [TestCase(32)]
    [TestCase(33)]
    [TestCase(64)]
    [TestCase(128)]
    [TestCase(256)]
    [TestCase(1024)]
    public void EncryptDecrypt_PreservesCompleteValue(
        int length)
    {
        string original = new('A', length);

        AssertRoundTrip(original);
    }

    [TestCase("ExampleUser")]
    [TestCase("ExampleUser@ExampleBot")]
    [TestCase("ExampleUser@LongBotPasswordName")]
    [TestCase("A longer example password with spaces!")]
    [TestCase("ABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789")]
    public void EncryptDecrypt_PreservesCredentials(
        string original)
    {
        AssertRoundTrip(original);
    }

    [TestCase("日本語のユーザー名")]
    [TestCase("中文用户名测试")]
    [TestCase("Éléonore@CompteBot")]
    [TestCase("ПарольДляПользователя")]
    [TestCase("ExampleUser🔐ExamplePassword")]
    [TestCase("123456789012345é")]
    public void EncryptDecrypt_PreservesUnicode(
        string original)
    {
        AssertRoundTrip(original);
    }

    private static void AssertRoundTrip(
        string original)
    {
        string encrypted = RijndaelSimple.Encrypt(
            original,
            PassPhrase,
            Salt,
            HashAlgorithm,
            PasswordIterations,
            InitializationVector,
            KeySize);

        string decrypted = RijndaelSimple.Decrypt(
            encrypted,
            PassPhrase,
            Salt,
            HashAlgorithm,
            PasswordIterations,
            InitializationVector,
            KeySize);

        Assert.That(
            decrypted,
            Is.EqualTo(original));
    }
}