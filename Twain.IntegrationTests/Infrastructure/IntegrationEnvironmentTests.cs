using Twain.Core;

namespace Twain.IntegrationTests.Infrastructure;

/// <summary>
/// Verifies that the integration testing environment
/// is isolated from the offline unit testing environment.
/// </summary>
[TestFixture]
[Category("Infrastructure")]
public sealed class IntegrationEnvironmentTests
{
    /// <summary>
    /// Verifies that the integration test host does not
    /// inherit the offline unit testing mode.
    /// </summary>
    [Test]
    public void IntegrationEnvironment_UnitTestMode_IsDisabled()
    {
        Assert.That(
            Globals.UnitTestMode,
            Is.False,
            "Integration tests must execute independently " +
            "of the offline unit testing environment.");
    }
}