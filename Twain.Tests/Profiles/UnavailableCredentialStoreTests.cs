using System;
using NUnit.Framework;
using Twain.Core.Profiles;

namespace Twain.Tests.Profiles;

[TestFixture]
public sealed class UnavailableCredentialStoreTests
{
    private readonly ICredentialStore _store =
        new UnavailableCredentialStore();

    private readonly Guid _credentialId =
        Guid.NewGuid();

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
            _store.HasPassword(_credentialId),
            Is.False);
    }

    [Test]
    public void GetPassword_ReturnsNull()
    {
        Assert.That(
            _store.GetPassword(_credentialId),
            Is.Null);
    }

    [Test]
    public void SetPassword_ThrowsPlatformNotSupportedException()
    {
        Assert.Throws<PlatformNotSupportedException>(
            () => _store.SetPassword(
                _credentialId,
                "ExamplePassword"));
    }

    [Test]
    public void SetPassword_FailureDoesNotRetainPassword()
    {
        Assert.Throws<PlatformNotSupportedException>(
            () => _store.SetPassword(
                _credentialId,
                "ExamplePassword"));

        Assert.Multiple(() =>
        {
            Assert.That(
                _store.HasPassword(_credentialId),
                Is.False);

            Assert.That(
                _store.GetPassword(_credentialId),
                Is.Null);
        });
    }

    [Test]
    public void DeletePassword_DoesNotThrow()
    {
        Assert.DoesNotThrow(
            () => _store.DeletePassword(
                _credentialId));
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
                _credentialId,
                null!));
    }

    [Test]
    public void SetPassword_EmptyPassword_Throws()
    {
        Assert.Throws<ArgumentException>(
            () => _store.SetPassword(
                _credentialId,
                string.Empty));
    }
}