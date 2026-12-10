using Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace Infrastructure.Database;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<InboxMessage> InboxMessages => Set<InboxMessage>();

    public DbSet<EmailOutboxMessage> EmailOutboxMessages => Set<EmailOutboxMessage>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        var inbox = modelBuilder.Entity<InboxMessage>();
        inbox.ToTable("inbox");
        inbox.HasKey(i => i.EventId);
        inbox.Property(i => i.ProcessedAt).IsRequired();

        var emailOutbox = modelBuilder.Entity<EmailOutboxMessage>();
        emailOutbox.ToTable("email_outbox");
        emailOutbox.HasKey(e => e.Id);
        emailOutbox.Property(e => e.EventId).IsRequired();
        emailOutbox.Property(e => e.UserId).IsRequired();
        emailOutbox.Property(e => e.TemplateId).HasConversion<short>().IsRequired();
        emailOutbox.Property(e => e.Status).HasConversion<short>().IsRequired();
        emailOutbox.Property(e => e.CreatedAt).IsRequired();
        emailOutbox.Property(e => e.SentAt);
        emailOutbox.Property(e => e.LastError);
        emailOutbox.HasIndex(e => e.EventId).IsUnique();
        emailOutbox.HasIndex(e => e.Status);
    }
}
