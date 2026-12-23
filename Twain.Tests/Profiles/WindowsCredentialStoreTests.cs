using System.Runtime.Versioning;
using NUnit.Framework;
using Twain.Core.Profiles;

namespace Twain.Tests.Profiles;

[TestFixture]
[Platform("Win")]
[SupportedOSPlatform("windows")]
[Category("Integration")]
public sealed class WindowsCredentialStoreTests
{
    private Guid _firstCredentialId;
    private Guid _secondCredentialId;

    private WindowsCredentialStore _store = null!;

    private string _targetPrefix = null!;

    [SetUp]
    public void SetUp()
    {
        _firstCredentialId = Guid.NewGuid();
        _secondCredentialId = Guid.NewGuid();

        _targetPrefix =
            $"Twain/Tests/{Guid.NewGuid():N}/";

        _store = new WindowsCredentialStore(
            _targetPrefix);
    }

    [TearDown]
    public void TearDown()
    {
        try
        {
            _store.DeletePassword(_firstCredentialId);
        }
        finally
        {
            _store.DeletePassword(_secondCredentialId);
        }
    }

    [Test]
    public void IsAvailable_OnWindows_ReturnsTrue()
    {
        Assert.That(
            _store.IsAvailable,
            Is.True);
    }

    [Test]
    public void HasPassword_NoStoredCredential_ReturnsFalse()
    {
        Assert.That(
            _store.HasPassword(_firstCredentialId),
            Is.False);
    }

    [Test]
    public void GetPassword_NoStoredCredential_ReturnsNull()
    {
        Assert.That(
            _store.GetPassword(_firstCredentialId),
            Is.Null);
    }

    [Test]
    public void SetPassword_StoresCredential()
    {
        _store.SetPassword(
            _firstCredentialId,
            "ExamplePassword");

        Assert.Multiple(() =>
        {
            Assert.That(
                _store.HasPassword(_firstCredentialId),
                Is.True);

            Assert.That(
                _store.GetPassword(_firstCredentialId),
                Is.EqualTo("ExamplePassword"));
        });
    }

    [Test]
    public void SetPassword_ExistingCredential_ReplacesPassword()
    {
        _store.SetPassword(
            _firstCredentialId,
            "OriginalPassword");

        _store.SetPassword(
            _firstCredentialId,
            "UpdatedPassword");

        Assert.That(
            _store.GetPassword(_firstCredentialId),
            Is.EqualTo("UpdatedPassword"));
    }

    [Test]
    public void GetPassword_NewStoreInstance_PreservesCredential()
    {
        _store.SetPassword(
            _firstCredentialId,
            "ExamplePassword");

        WindowsCredentialStore newStore =
            new(_targetPrefix);

        Assert.That(
            newStore.GetPassword(_firstCredentialId),
            Is.EqualTo("ExamplePassword"));
    }

    [Test]
    public void SetPassword_MultipleCredentials_KeepsCredentialsSeparate()
    {
        _store.SetPassword(
            _firstCredentialId,
            "FirstPassword");

        _store.SetPassword(
            _secondCredentialId,
            "SecondPassword");

        Assert.Multiple(() =>
        {
            Assert.That(
                _store.GetPassword(_firstCredentialId),
                Is.EqualTo("FirstPassword"));

            Assert.That(
                _store.GetPassword(_secondCredentialId),
                Is.EqualTo("SecondPassword"));
        });
    }

    [TestCase("Password123!")]
    [TestCase("Pässwörd")]
    [TestCase("密码测试")]
    [TestCase("パスワード")]
    [TestCase("كلمة المرور")]
    [TestCase("Password🔐")]
    [TestCase(" Password with spaces ")]
    public void SetPassword_PreservesPasswordExactly(
        string password)
    {
        _store.SetPassword(
            _firstCredentialId,
            password);

        Assert.That(
            _store.GetPassword(_firstCredentialId),
            Is.EqualTo(password));
    }

    [Test]
    public void DeletePassword_RemovesCredential()
    {
        _store.SetPassword(
            _firstCredentialId,
            "ExamplePassword");

        _store.DeletePassword(
            _firstCredentialId);

        Assert.Multiple(() =>
        {
            Assert.That(
                _store.HasPassword(_firstCredentialId),
                Is.False);

            Assert.That(
                _store.GetPassword(_firstCredentialId),
                Is.Null);
        });
    }

    [Test]
    public void DeletePassword_NonexistentCredential_DoesNotThrow()
    {
        Assert.DoesNotThrow(
            () => _store.DeletePassword(
                _firstCredentialId));
    }

    [Test]
    public void DeletePassword_DoesNotAffectOtherCredentials()
    {
        _store.SetPassword(
            _firstCredentialId,
            "FirstPassword");

        _store.SetPassword(
            _secondCredentialId,
            "SecondPassword");

        _store.DeletePassword(
            _firstCredentialId);

        Assert.Multiple(() =>
        {
            Assert.That(
                _store.HasPassword(_firstCredentialId),
                Is.False);

            Assert.That(
                _store.GetPassword(_secondCredentialId),
                Is.EqualTo("SecondPassword"));
        });
    }

    [Test]
    public void HasPassword_EmptyCredentialID_Throws()
    {
        Assert.Throws<ArgumentException>(
            () => _store.HasPassword(Guid.Empty));
    }

    [Test]
    public void GetPassword_EmptyCredentialID_Throws()
    {
        Assert.Throws<ArgumentException>(
            () => _store.GetPassword(Guid.Empty));
    }

    [Test]
    public void SetPassword_EmptyCredentialID_Throws()
    {
        Assert.Throws<ArgumentException>(
            () => _store.SetPassword(
                Guid.Empty,
                "ExamplePassword"));
    }

    [Test]
    public void DeletePassword_EmptyCredentialID_Throws()
    {
        Assert.Throws<ArgumentException>(
            () => _store.DeletePassword(Guid.Empty));
    }

    [Test]
    public void SetPassword_NullPassword_Throws()
    {
        Assert.Throws<ArgumentNullException>(
            () => _store.SetPassword(
                _firstCredentialId,
                null!));
    }

    [Test]
    public void SetPassword_EmptyPassword_Throws()
    {
        Assert.Throws<ArgumentException>(
            () => _store.SetPassword(
                _firstCredentialId,
                string.Empty));
    }

    [Test]
    public void SetPassword_MaximumSupportedLength_Succeeds()
    {
        string password = new('a', 1280);

        _store.SetPassword(
            _firstCredentialId,
            password);

        Assert.That(
            _store.GetPassword(_firstCredentialId),
            Is.EqualTo(password));
    }

    [Test]
    public void SetPassword_ExceedsMaximumLength_Throws()
    {
        string password = new('a', 1281);

        Assert.Throws<ArgumentException>(
            () => _store.SetPassword(
                _firstCredentialId,
                password));

        Assert.That(
            _store.HasPassword(_firstCredentialId),
            Is.False);
    }

    [Test]
    public void SetPassword_InvalidReplacement_PreservesExistingCredential()
    {
        _store.SetPassword(
            _firstCredentialId,
            "OriginalPassword");

        string oversizedPassword = new('a', 1281);

        Assert.Throws<ArgumentException>(
            () => _store.SetPassword(
                _firstCredentialId,
                oversizedPassword));

        Assert.That(
            _store.GetPassword(_firstCredentialId),
            Is.EqualTo("OriginalPassword"));
    }

    [Test]
    public void ReusedNumericProfileID_DoesNotReuseCredential()
    {
        ProfileMetadata original =
            ProfileMetadataFactory.Create(
                1,
                "OriginalUser");

        ProfileMetadata replacement =
            ProfileMetadataFactory.Create(
                1,
                "ReplacementUser");

        // Register both identifiers for automatic cleanup.
        _firstCredentialId = original.CredentialID;
        _secondCredentialId = replacement.CredentialID;

        _store.SetPassword(
            original.CredentialID,
            "OriginalPassword");

        Assert.Multiple(() =>
        {
            Assert.That(
                replacement.ID,
                Is.EqualTo(original.ID));

            Assert.That(
                replacement.CredentialID,
                Is.Not.EqualTo(original.CredentialID));

            Assert.That(
                _store.HasPassword(
                    replacement.CredentialID),
                Is.False);

            Assert.That(
                _store.GetPassword(
                    replacement.CredentialID),
                Is.Null);

            Assert.That(
                _store.GetPassword(
                    original.CredentialID),
                Is.EqualTo("OriginalPassword"));
        });
    }
}