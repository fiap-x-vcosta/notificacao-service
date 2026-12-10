using Domain.Entities;
using Domain.Enums;
using Infrastructure.Database;
using Infrastructure.Database.Repositories;
using Microsoft.EntityFrameworkCore;

namespace UnitTests.Infrastructure;

public sealed class RepositoriesTests
{
    private static AppDbContext CreateDb() =>
        new(new DbContextOptionsBuilder<AppDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

    [Fact]
    public async Task Inbox_AddEExists_FuncionamAposSave()
    {
        // Arrange
        await using var db = CreateDb();
        var repository = new InboxRepository(db);
        var unitOfWork = new UnitOfWork(db);
        var eventId = Guid.NewGuid();

        // Act
        var before = await repository.ExistsAsync(eventId);
        await repository.AddAsync(InboxMessage.Create(eventId, DateTimeOffset.UtcNow));
        await unitOfWork.SaveChangesAsync();
        var after = await repository.ExistsAsync(eventId);

        // Assert
        Assert.False(before);
        Assert.True(after);
    }

    [Fact]
    public async Task EmailOutbox_AddEGetByEventId_RetornaMensagem()
    {
        // Arrange
        await using var db = CreateDb();
        var repository = new EmailOutboxRepository(db);
        var unitOfWork = new UnitOfWork(db);
        var eventId = Guid.NewGuid();
        var message = EmailOutboxMessage.Create(
            eventId, Guid.NewGuid(), EmailTemplateId.VideoProcessamentoSucesso);

        // Act
        var missing = await repository.GetByEventIdAsync(eventId);
        await repository.AddAsync(message);
        await unitOfWork.SaveChangesAsync();
        var found = await repository.GetByEventIdAsync(eventId);

        // Assert
        Assert.Null(missing);
        Assert.NotNull(found);
        Assert.Equal(message.Id, found.Id);
        Assert.Equal(EmailOutboxStatus.Pending, found.Status);
        Assert.Equal(EmailTemplateId.VideoProcessamentoSucesso, found.TemplateId);
    }
}
