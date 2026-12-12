using Infrastructure.Database;
using Microsoft.EntityFrameworkCore;
using Testcontainers.PostgreSql;

namespace UnitTests.Infrastructure;

public sealed class PostgresEventLockTests : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder("postgres:16-alpine")
        .WithDatabase("notificacao_lock_tests")
        .WithUsername("postgres")
        .WithPassword("postgres")
        .Build();

    public async Task InitializeAsync()
    {
        if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("DOCKER_HOST"))
            && File.Exists("/var/run/docker.sock"))
        {
            Environment.SetEnvironmentVariable("DOCKER_HOST", "unix:///var/run/docker.sock");
        }

        await _postgres.StartAsync();
    }

    public async Task DisposeAsync() => await _postgres.DisposeAsync();

    [Fact]
    public async Task AcquireAsync_MesmoEvento_SegundoAguardaLiberacaoDoPrimeiro()
    {
        // Arrange
        var eventId = Guid.NewGuid();
        await using var dbA = CreateDb();
        await using var dbB = CreateDb();
        var primeiro = await new PostgresEventLock(dbA).AcquireAsync(eventId);

        // Act
        var segundoTask = new PostgresEventLock(dbB).AcquireAsync(eventId);
        var concluiuAntes = await Task.WhenAny(segundoTask, Task.Delay(TimeSpan.FromMilliseconds(500))) == segundoTask;
        await primeiro.DisposeAsync();
        var segundo = await segundoTask.WaitAsync(TimeSpan.FromSeconds(10));
        await segundo.DisposeAsync();

        // Assert
        Assert.False(concluiuAntes);
    }

    [Fact]
    public async Task AcquireAsync_EventosDiferentes_NaoSeBloqueiam()
    {
        // Arrange
        await using var dbA = CreateDb();
        await using var dbB = CreateDb();
        var primeiro = await new PostgresEventLock(dbA).AcquireAsync(Guid.NewGuid());

        // Act
        var segundo = await new PostgresEventLock(dbB)
            .AcquireAsync(Guid.NewGuid())
            .WaitAsync(TimeSpan.FromSeconds(10));

        // Assert
        await segundo.DisposeAsync();
        await primeiro.DisposeAsync();
    }

    [Fact]
    public async Task AcquireAsync_AposLiberar_PermiteNovaAquisicao()
    {
        // Arrange
        var eventId = Guid.NewGuid();
        await using var db = CreateDb();
        var eventLock = new PostgresEventLock(db);
        var primeiro = await eventLock.AcquireAsync(eventId);
        await primeiro.DisposeAsync();

        // Act
        var segundo = await eventLock.AcquireAsync(eventId).WaitAsync(TimeSpan.FromSeconds(10));

        // Assert
        await segundo.DisposeAsync();
    }

    [Fact]
    public async Task AcquireAsync_Cancelado_LancaELiberaConexao()
    {
        // Arrange
        var eventId = Guid.NewGuid();
        await using var dbA = CreateDb();
        await using var dbB = CreateDb();
        var primeiro = await new PostgresEventLock(dbA).AcquireAsync(eventId);
        using var cts = new CancellationTokenSource(TimeSpan.FromMilliseconds(300));

        // Act
        var tentativa = new PostgresEventLock(dbB).AcquireAsync(eventId, cts.Token);

        // Assert
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => tentativa);
        await primeiro.DisposeAsync();
    }

    private AppDbContext CreateDb() =>
        new(new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(_postgres.GetConnectionString())
            .Options);
}
