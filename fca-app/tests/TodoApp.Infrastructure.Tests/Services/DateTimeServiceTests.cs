using FluentAssertions;
using TodoApp.Infrastructure.Services;

namespace TodoApp.Infrastructure.Tests.Services;

public class DateTimeServiceTests
{
    private readonly DateTimeService _service = new();

    [Fact]
    public void UtcNow_ShouldReturnCurrentUtcTime()
    {
        // Arrange
        var before = DateTime.UtcNow;

        // Act
        var result = _service.UtcNow;

        // Assert
        var after = DateTime.UtcNow;
        result.Should().BeOnOrAfter(before);
        result.Should().BeOnOrBefore(after);
    }

    [Fact]
    public void UtcNow_ShouldReturnUtcKind()
    {
        // Act
        var result = _service.UtcNow;

        // Assert
        result.Kind.Should().Be(DateTimeKind.Utc);
    }

    [Fact]
    public void UtcNow_MultipleCalls_ShouldReturnIncreasingValues()
    {
        // Act
        var first = _service.UtcNow;
        var second = _service.UtcNow;

        // Assert
        second.Should().BeOnOrAfter(first);
    }
}
