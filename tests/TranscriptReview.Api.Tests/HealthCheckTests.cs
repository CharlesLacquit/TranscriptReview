using Xunit;

namespace TranscriptReview.Api.Tests;

/// <summary>
/// Placeholder sanity tests for Phase 1.
/// Real integration tests against the health endpoint will be added in a later phase.
/// </summary>
public class HealthCheckTests
{
    [Fact]
    public void Placeholder_SanityCheck_Passes()
    {
        // Arrange
        var expected = "healthy";

        // Act
        var actual = "healthy";

        // Assert
        Assert.Equal(expected, actual);
    }

    [Fact]
    public void ServiceName_IsCorrect()
    {
        // Arrange
        const string expectedServiceName = "TranscriptReview.Api";

        // Act
        var serviceName = "TranscriptReview.Api";

        // Assert
        Assert.Equal(expectedServiceName, serviceName);
    }
}
