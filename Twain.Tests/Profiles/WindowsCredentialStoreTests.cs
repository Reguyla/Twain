using System;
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
    private const int FirstProfileID = 1;
    private const int SecondProfileID = 2;

    private WindowsCredentialStore _store = null!;

    private string _targetPrefix = null!;

    [SetUp]
    public void SetUp()
    {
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
            _store.DeletePassword(FirstProfileID);
        }
        finally
        {
            _store.DeletePassword(SecondProfileID);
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
            _store.HasPassword(FirstProfileID),
            Is.False);
    }

    [Test]
    public void GetPassword_NoStoredCredential_ReturnsNull()
    {
        Assert.That(
            _store.GetPassword(FirstProfileID),
            Is.Null);
    }

    [Test]
    public void SetPassword_StoresCredential()
    {
        _store.SetPassword(
            FirstProfileID,
            "ExamplePassword");

        Assert.Multiple(() =>
        {
            Assert.That(
                _store.HasPassword(FirstProfileID),
                Is.True);

            Assert.That(
                _store.GetPassword(FirstProfileID),
                Is.EqualTo("ExamplePassword"));
        });
    }

    [Test]
    public void SetPassword_ExistingCredential_ReplacesPassword()
    {
        _store.SetPassword(
            FirstProfileID,
            "OriginalPassword");

        _store.SetPassword(
            FirstProfileID,
            "UpdatedPassword");

        Assert.That(
            _store.GetPassword(FirstProfileID),
            Is.EqualTo("UpdatedPassword"));
    }

    [Test]
    public void GetPassword_NewStoreInstance_PreservesCredential()
    {
        _store.SetPassword(
            FirstProfileID,
            "ExamplePassword");

        WindowsCredentialStore newStore =
            new(_targetPrefix);

        Assert.That(
            newStore.GetPassword(FirstProfileID),
            Is.EqualTo("ExamplePassword"));
    }

    [Test]
    public void SetPassword_MultipleProfiles_KeepsCredentialsSeparate()
    {
        _store.SetPassword(
            FirstProfileID,
            "FirstPassword");

        _store.SetPassword(
            SecondProfileID,
            "SecondPassword");

        Assert.Multiple(() =>
        {
            Assert.That(
                _store.GetPassword(FirstProfileID),
                Is.EqualTo("FirstPassword"));

            Assert.That(
                _store.GetPassword(SecondProfileID),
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
            FirstProfileID,
            password);

        Assert.That(
            _store.GetPassword(FirstProfileID),
            Is.EqualTo(password));
    }

    [Test]
    public void DeletePassword_RemovesCredential()
    {
        _store.SetPassword(
            FirstProfileID,
            "ExamplePassword");

        _store.DeletePassword(
            FirstProfileID);

        Assert.Multiple(() =>
        {
            Assert.That(
                _store.HasPassword(FirstProfileID),
                Is.False);

            Assert.That(
                _store.GetPassword(FirstProfileID),
                Is.Null);
        });
    }

    [Test]
    public void DeletePassword_NonexistentCredential_DoesNotThrow()
    {
        Assert.DoesNotThrow(
            () => _store.DeletePassword(
                FirstProfileID));
    }

    [Test]
    public void DeletePassword_DoesNotAffectOtherProfiles()
    {
        _store.SetPassword(
            FirstProfileID,
            "FirstPassword");

        _store.SetPassword(
            SecondProfileID,
            "SecondPassword");

        _store.DeletePassword(
            FirstProfileID);

        Assert.Multiple(() =>
        {
            Assert.That(
                _store.HasPassword(FirstProfileID),
                Is.False);

            Assert.That(
                _store.GetPassword(SecondProfileID),
                Is.EqualTo("SecondPassword"));
        });
    }

    [TestCase(-1)]
    [TestCase(0)]
    public void HasPassword_InvalidProfileID_Throws(
        int profileId)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => _store.HasPassword(profileId));
    }

    [TestCase(-1)]
    [TestCase(0)]
    public void GetPassword_InvalidProfileID_Throws(
        int profileId)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => _store.GetPassword(profileId));
    }

    [TestCase(-1)]
    [TestCase(0)]
    public void SetPassword_InvalidProfileID_Throws(
        int profileId)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => _store.SetPassword(
                profileId,
                "ExamplePassword"));
    }

    [TestCase(-1)]
    [TestCase(0)]
    public void DeletePassword_InvalidProfileID_Throws(
        int profileId)
    {
        Assert.Throws<ArgumentOutOfRangeException>(
            () => _store.DeletePassword(profileId));
    }

    [Test]
    public void SetPassword_NullPassword_Throws()
    {
        Assert.Throws<ArgumentNullException>(
            () => _store.SetPassword(
                FirstProfileID,
                null!));
    }

    [Test]
    public void SetPassword_EmptyPassword_Throws()
    {
        Assert.Throws<ArgumentException>(
            () => _store.SetPassword(
                FirstProfileID,
                string.Empty));
    }

    [Test]
    public void SetPassword_MaximumSupportedLength_Succeeds()
    {
        string password = new('a', 1280);

        _store.SetPassword(
            FirstProfileID,
            password);

        Assert.That(
            _store.GetPassword(FirstProfileID),
            Is.EqualTo(password));
    }

    [Test]
    public void SetPassword_ExceedsMaximumLength_Throws()
    {
        string password = new('a', 1281);

        Assert.Throws<ArgumentException>(
            () => _store.SetPassword(
                FirstProfileID,
                password));

        Assert.That(
            _store.HasPassword(FirstProfileID),
            Is.False);
    }

    [Test]
    public void SetPassword_InvalidReplacement_PreservesExistingCredential()
    {
        _store.SetPassword(
            FirstProfileID,
            "OriginalPassword");

        string oversizedPassword = new('a', 1281);

        Assert.Throws<ArgumentException>(
            () => _store.SetPassword(
                FirstProfileID,
                oversizedPassword));

        Assert.That(
            _store.GetPassword(FirstProfileID),
            Is.EqualTo("OriginalPassword"));
    }
}