using NUnit.Framework;
using Twain.Core.Profiles;

namespace Twain.Tests.Profiles;

[TestFixture]
public sealed class ProfileStorageHealthTests
{
    [Test]
    public void BothFilesMissing_IsUninitialized()
    {
        ProfileStorageHealth health = new(
            ProfileStorageFileStatus.Missing,
            ProfileStorageFileStatus.Missing);

        Assert.Multiple(() =>
        {
            Assert.That(health.IsUninitialized, Is.True);
            Assert.That(health.IsPrimaryValid, Is.False);
            Assert.That(health.IsBackupValid, Is.False);
            Assert.That(health.CanRecoverFromBackup, Is.False);
            Assert.That(health.RequiresAttention, Is.False);
            Assert.That(health.HasAccessProblem, Is.False);
        });
    }

    [Test]
    public void BothFilesValid_StorageIsHealthy()
    {
        ProfileStorageHealth health = new(
            ProfileStorageFileStatus.Valid,
            ProfileStorageFileStatus.Valid);

        Assert.Multiple(() =>
        {
            Assert.That(health.IsUninitialized, Is.False);
            Assert.That(health.IsPrimaryValid, Is.True);
            Assert.That(health.IsBackupValid, Is.True);
            Assert.That(health.CanRecoverFromBackup, Is.False);
            Assert.That(health.RequiresAttention, Is.False);
            Assert.That(health.HasAccessProblem, Is.False);
        });
    }

    [Test]
    public void PrimaryValid_BackupMissing_DoesNotRequireRecovery()
    {
        ProfileStorageHealth health = new(
            ProfileStorageFileStatus.Valid,
            ProfileStorageFileStatus.Missing);

        Assert.Multiple(() =>
        {
            Assert.That(health.IsPrimaryValid, Is.True);
            Assert.That(health.IsBackupValid, Is.False);
            Assert.That(health.CanRecoverFromBackup, Is.False);
            Assert.That(health.RequiresAttention, Is.False);
        });
    }

    [TestCase(ProfileStorageFileStatus.Missing)]
    [TestCase(ProfileStorageFileStatus.Invalid)]
    public void PrimaryMissingOrInvalid_ValidBackup_CanRecover(
        ProfileStorageFileStatus primaryStatus)
    {
        ProfileStorageHealth health = new(
            primaryStatus,
            ProfileStorageFileStatus.Valid);

        Assert.Multiple(() =>
        {
            Assert.That(health.IsPrimaryValid, Is.False);
            Assert.That(health.IsBackupValid, Is.True);
            Assert.That(health.CanRecoverFromBackup, Is.True);
            Assert.That(health.RequiresAttention, Is.True);
        });
    }

    [Test]
    public void BothFilesInvalid_CannotRecover()
    {
        ProfileStorageHealth health = new(
            ProfileStorageFileStatus.Invalid,
            ProfileStorageFileStatus.Invalid);

        Assert.Multiple(() =>
        {
            Assert.That(health.CanRecoverFromBackup, Is.False);
            Assert.That(health.RequiresAttention, Is.True);
        });
    }

    [Test]
    public void PrimaryInaccessible_ValidBackup_CannotRecover()
    {
        ProfileStorageHealth health = new(
            ProfileStorageFileStatus.Inaccessible,
            ProfileStorageFileStatus.Valid);

        Assert.Multiple(() =>
        {
            Assert.That(health.CanRecoverFromBackup, Is.False);
            Assert.That(health.RequiresAttention, Is.True);
            Assert.That(health.HasAccessProblem, Is.True);
        });
    }

    [Test]
    public void PrimaryInvalid_BackupInaccessible_CannotRecover()
    {
        ProfileStorageHealth health = new(
            ProfileStorageFileStatus.Invalid,
            ProfileStorageFileStatus.Inaccessible);

        Assert.Multiple(() =>
        {
            Assert.That(health.CanRecoverFromBackup, Is.False);
            Assert.That(health.RequiresAttention, Is.True);
            Assert.That(health.HasAccessProblem, Is.True);
        });
    }

    [Test]
    public void PrimaryValid_BackupInvalid_DoesNotRequireRecovery()
    {
        ProfileStorageHealth health = new(
            ProfileStorageFileStatus.Valid,
            ProfileStorageFileStatus.Invalid);

        Assert.Multiple(() =>
        {
            Assert.That(health.IsPrimaryValid, Is.True);
            Assert.That(health.IsBackupValid, Is.False);
            Assert.That(health.CanRecoverFromBackup, Is.False);
            Assert.That(health.RequiresAttention, Is.False);
        });
    }

    [Test]
    public void PrimaryUnsupportedSchema_ValidBackup_CannotRecover()
    {
        ProfileStorageHealth health = new(
            ProfileStorageFileStatus.UnsupportedSchema,
            ProfileStorageFileStatus.Valid);

        Assert.Multiple(() =>
        {
            Assert.That(
                health.HasUnsupportedSchema,
                Is.True);

            Assert.That(
                health.CanRecoverFromBackup,
                Is.False);

            Assert.That(
                health.RequiresAttention,
                Is.True);

            Assert.That(
                health.IsPrimaryValid,
                Is.False);
        });
    }

    [Test]
    public void PrimaryInvalid_BackupUnsupportedSchema_CannotRecover()
    {
        ProfileStorageHealth health = new(
            ProfileStorageFileStatus.Invalid,
            ProfileStorageFileStatus.UnsupportedSchema);

        Assert.Multiple(() =>
        {
            Assert.That(
                health.HasUnsupportedSchema,
                Is.True);

            Assert.That(
                health.CanRecoverFromBackup,
                Is.False);

            Assert.That(
                health.RequiresAttention,
                Is.True);
        });
    }

    [Test]
    public void PrimaryValid_BackupUnsupportedSchema_IsDetected()
    {
        ProfileStorageHealth health = new(
            ProfileStorageFileStatus.Valid,
            ProfileStorageFileStatus.UnsupportedSchema);

        Assert.Multiple(() =>
        {
            Assert.That(
                health.HasUnsupportedSchema,
                Is.True);

            Assert.That(
                health.IsPrimaryValid,
                Is.True);

            Assert.That(
                health.CanRecoverFromBackup,
                Is.False);
        });
    }

    [Test]
    public void BothFilesValid_HasNoUnsupportedSchema()
    {
        ProfileStorageHealth health = new(
            ProfileStorageFileStatus.Valid,
            ProfileStorageFileStatus.Valid);

        Assert.That(
            health.HasUnsupportedSchema,
            Is.False);
    }
}