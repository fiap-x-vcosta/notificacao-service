using Domain.Entities;

namespace UnitTests.Domain.Entities;

public sealed class InboxMessageTests
{
    [Fact]
    public void Create_DefineEventIdEProcessedAt()
    {
        // Arrange
        var eventId = Guid.NewGuid();
        var processedAt = DateTimeOffset.UtcNow;

        // Act
        var inbox = InboxMessage.Create(eventId, processedAt);

        // Assert
        Assert.Equal(eventId, inbox.EventId);
        Assert.Equal(processedAt, inbox.ProcessedAt);
    }
}
