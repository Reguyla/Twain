using System;
using NUnit.Framework;
using Twain.Core.Profiles;

namespace Twain.Tests.Profiles;

[TestFixture]
public sealed class UnavailableCredentialStoreTests
{
    private readonly ICredentialStore _store =
        new UnavailableCredentialStore();

    [Test]
    public void IsAvailable_ReturnsFalse()
    {
        Assert.That(
            _store.IsAvailable,
            Is.False);
    }

    [Test]
    public void HasPassword_ReturnsFalse()
    {
        Assert.That(
            _store.HasPassword(1),
            Is.False);
    }

    [Test]
    public void GetPassword_ReturnsNull()
    {
        Assert.That(
            _store.GetPassword(1),
            Is.Null);
    }

    [Test]
    public void SetPassword_ThrowsPlatformNotSupportedException()
    {
        Assert.Throws<PlatformNotSupportedException>(
            () => _store.SetPassword(
                1,
                "ExamplePassword"));
    }

    [Test]
    public void SetPassword_FailureDoesNotRetainPassword()
    {
        Assert.Throws<PlatformNotSupportedException>(
            () => _store.SetPassword(
                1,
                "ExamplePassword"));

        Assert.Multiple(() =>
        {
            Assert.That(
                _store.HasPassword(1),
                Is.False);

            Assert.That(
                _store.GetPassword(1),
                Is.Null);
        });
    }

    [Test]
    public void DeletePassword_DoesNotThrow()
    {
        Assert.DoesNotThrow(
            () => _store.DeletePassword(1));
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
                1,
                null!));
    }

    [Test]
    public void SetPassword_EmptyPassword_Throws()
    {
        Assert.Throws<ArgumentException>(
            () => _store.SetPassword(
                1,
                string.Empty));
    }
}