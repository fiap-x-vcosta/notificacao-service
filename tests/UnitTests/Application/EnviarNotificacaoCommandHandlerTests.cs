using Application.Abstractions.Clients;
using Application.Abstractions.Email;
using Application.Abstractions.Persistence;
using Application.UseCases.Notificacao.Commands.EnviarNotificacao;
using Domain.Entities;
using Domain.Enums;
using Domain.Exceptions;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;

namespace UnitTests.Application;

public sealed class EnviarNotificacaoCommandHandlerTests
{
    private readonly Mock<IInboxRepository> _inbox = new();
    private readonly Mock<IEmailOutboxRepository> _outbox = new();
    private readonly Mock<IUnitOfWork> _unitOfWork = new();
    private readonly Mock<IAutenticacaoEmailClient> _autenticacao = new();
    private readonly Mock<IUploadVideoClient> _upload = new();
    private readonly Mock<IEmailSender> _sender = new();

    private EnviarNotificacaoCommandHandler CreateHandler() =>
        new(
            _inbox.Object,
            _outbox.Object,
            _unitOfWork.Object,
            _autenticacao.Object,
            _upload.Object,
            _sender.Object,
            NullLogger<EnviarNotificacaoCommandHandler>.Instance);

    private static EnviarNotificacaoCommand CreateCommand(
        EmailTemplateId templateId = EmailTemplateId.VideoProcessamentoSucesso,
        string? motivo = null) =>
        new(Guid.NewGuid(), Guid.NewGuid(), Guid.NewGuid(), templateId, motivo);

    [Fact]
    public async Task Handle_InboxJaExiste_NaoFazNada()
    {
        // Arrange
        var command = CreateCommand();
        _inbox.Setup(i => i.ExistsAsync(command.EventId, It.IsAny<CancellationToken>())).ReturnsAsync(true);

        // Act
        await CreateHandler().Handle(command, CancellationToken.None);

        // Assert
        _outbox.Verify(
            o => o.GetByEventIdAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
        _sender.Verify(
            s => s.SendAsync(
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_SucessoComNomeDisponivel_EnviaEMarcaEnviado()
    {
        // Arrange
        var command = CreateCommand();
        EmailOutboxMessage? saved = null;
        _autenticacao.Setup(a => a.ObterEmailAsync(command.UserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync("user@example.com");
        _upload.Setup(u => u.ObterVideoAsync(command.VideoId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new VideoMetadata("aula.mp4"));
        _outbox.Setup(o => o.AddAsync(It.IsAny<EmailOutboxMessage>(), It.IsAny<CancellationToken>()))
            .Callback<EmailOutboxMessage, CancellationToken>((m, _) => saved = m)
            .Returns(Task.CompletedTask);
        InboxMessage? inboxSaved = null;
        _inbox.Setup(i => i.AddAsync(It.IsAny<InboxMessage>(), It.IsAny<CancellationToken>()))
            .Callback<InboxMessage, CancellationToken>((m, _) => inboxSaved = m)
            .Returns(Task.CompletedTask);

        // Act
        await CreateHandler().Handle(command, CancellationToken.None);

        // Assert
        Assert.NotNull(saved);
        Assert.Equal(EmailOutboxStatus.Sent, saved.Status);
        Assert.Equal(command.UserId, saved.UserId);
        Assert.Equal(EmailTemplateId.VideoProcessamentoSucesso, saved.TemplateId);
        Assert.NotNull(inboxSaved);
        Assert.Equal(command.EventId, inboxSaved.EventId);
        _sender.Verify(
            s => s.SendAsync(
                "user@example.com",
                "Processamento do vídeo concluído",
                It.Is<string>(b => b.Contains("aula.mp4") && !b.Contains(command.VideoId.ToString())),
                It.IsAny<CancellationToken>()),
            Times.Once);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Exactly(2));
    }

    [Fact]
    public async Task Handle_FalhaComMotivo_EnviaMotivoSemVideoId()
    {
        // Arrange
        var command = CreateCommand(EmailTemplateId.VideoProcessamentoFalha, "codec inválido");
        _autenticacao.Setup(a => a.ObterEmailAsync(command.UserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync("user@example.com");
        _upload.Setup(u => u.ObterVideoAsync(command.VideoId, It.IsAny<CancellationToken>()))
            .ReturnsAsync((VideoMetadata?)null);

        // Act
        await CreateHandler().Handle(command, CancellationToken.None);

        // Assert
        _sender.Verify(
            s => s.SendAsync(
                "user@example.com",
                "Falha no processamento do vídeo",
                It.Is<string>(b => b.Contains("codec inválido") && !b.Contains(command.VideoId.ToString())),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_UploadIndisponivel_EnviaSemNome()
    {
        // Arrange
        var command = CreateCommand();
        _autenticacao.Setup(a => a.ObterEmailAsync(command.UserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync("user@example.com");
        _upload.Setup(u => u.ObterVideoAsync(command.VideoId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new HttpRequestException("down"));
        EmailOutboxMessage? saved = null;
        _outbox.Setup(o => o.AddAsync(It.IsAny<EmailOutboxMessage>(), It.IsAny<CancellationToken>()))
            .Callback<EmailOutboxMessage, CancellationToken>((m, _) => saved = m)
            .Returns(Task.CompletedTask);

        // Act
        await CreateHandler().Handle(command, CancellationToken.None);

        // Assert
        Assert.NotNull(saved);
        Assert.Equal(EmailOutboxStatus.Sent, saved.Status);
        _sender.Verify(
            s => s.SendAsync(
                "user@example.com",
                "Processamento do vídeo concluído",
                It.Is<string>(b => !b.Contains('"')),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }

    [Fact]
    public async Task Handle_UploadCancelado_Propaga()
    {
        // Arrange
        var command = CreateCommand();
        _autenticacao.Setup(a => a.ObterEmailAsync(command.UserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync("user@example.com");
        _upload.Setup(u => u.ObterVideoAsync(command.VideoId, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new OperationCanceledException());

        // Act & Assert
        await Assert.ThrowsAsync<OperationCanceledException>(
            () => CreateHandler().Handle(command, CancellationToken.None));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    public async Task Handle_EmailNaoEncontrado_LancaENaoEnvia(string? email)
    {
        // Arrange
        var command = CreateCommand();
        _autenticacao.Setup(a => a.ObterEmailAsync(command.UserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(email);

        // Act & Assert
        await Assert.ThrowsAsync<DomainNotFoundException>(
            () => CreateHandler().Handle(command, CancellationToken.None));
        _sender.Verify(
            s => s.SendAsync(
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task Handle_FalhaNoEnvio_MarcaFailedERelanca()
    {
        // Arrange
        var command = CreateCommand();
        EmailOutboxMessage? saved = null;
        _autenticacao.Setup(a => a.ObterEmailAsync(command.UserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync("user@example.com");
        _outbox.Setup(o => o.AddAsync(It.IsAny<EmailOutboxMessage>(), It.IsAny<CancellationToken>()))
            .Callback<EmailOutboxMessage, CancellationToken>((m, _) => saved = m)
            .Returns(Task.CompletedTask);
        _sender.Setup(s => s.SendAsync(
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ThrowsAsync(new InvalidOperationException("sendgrid 500"));

        // Act & Assert
        await Assert.ThrowsAsync<InvalidOperationException>(
            () => CreateHandler().Handle(command, CancellationToken.None));
        Assert.NotNull(saved);
        Assert.Equal(EmailOutboxStatus.Failed, saved.Status);
        Assert.Equal("sendgrid 500", saved.LastError);
        _inbox.Verify(i => i.AddAsync(It.IsAny<InboxMessage>(), It.IsAny<CancellationToken>()), Times.Never);
    }

    [Fact]
    public async Task Handle_OutboxJaEnviado_RegistraInboxSemReenviar()
    {
        // Arrange
        var command = CreateCommand();
        var existing = EmailOutboxMessage.Create(command.EventId, command.UserId, command.TemplateId);
        existing.MarkSent();
        _outbox.Setup(o => o.GetByEventIdAsync(command.EventId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing);

        // Act
        await CreateHandler().Handle(command, CancellationToken.None);

        // Assert
        _inbox.Verify(
            i => i.AddAsync(It.Is<InboxMessage>(m => m.EventId == command.EventId), It.IsAny<CancellationToken>()),
            Times.Once);
        _unitOfWork.Verify(u => u.SaveChangesAsync(It.IsAny<CancellationToken>()), Times.Once);
        _sender.Verify(
            s => s.SendAsync(
                It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<CancellationToken>()),
            Times.Never);
        _autenticacao.Verify(
            a => a.ObterEmailAsync(It.IsAny<Guid>(), It.IsAny<CancellationToken>()),
            Times.Never);
    }

    [Fact]
    public async Task Handle_OutboxFailedExistente_ResolveEmailENomeEReenvia()
    {
        // Arrange
        var command = CreateCommand(EmailTemplateId.VideoUploadFalha, "formato inválido");
        var existing = EmailOutboxMessage.Create(command.EventId, command.UserId, command.TemplateId);
        existing.MarkFailed("timeout");
        _outbox.Setup(o => o.GetByEventIdAsync(command.EventId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(existing);
        _autenticacao.Setup(a => a.ObterEmailAsync(command.UserId, It.IsAny<CancellationToken>()))
            .ReturnsAsync("user@example.com");
        _upload.Setup(u => u.ObterVideoAsync(command.VideoId, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new VideoMetadata("aula.mp4"));

        // Act
        await CreateHandler().Handle(command, CancellationToken.None);

        // Assert
        Assert.Equal(EmailOutboxStatus.Sent, existing.Status);
        _autenticacao.Verify(
            a => a.ObterEmailAsync(command.UserId, It.IsAny<CancellationToken>()),
            Times.Once);
        _sender.Verify(
            s => s.SendAsync(
                "user@example.com",
                "Falha no envio do vídeo",
                It.Is<string>(b => b.Contains("aula.mp4") && b.Contains("formato inválido")),
                It.IsAny<CancellationToken>()),
            Times.Once);
    }
}
