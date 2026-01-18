using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TodoApp.Domain.Entities;

namespace TodoApp.Infrastructure.Data.Configurations;

public class IntegrationEventOutboxConfiguration : IEntityTypeConfiguration<IntegrationEventOutbox>
{
    public void Configure(EntityTypeBuilder<IntegrationEventOutbox> builder)
    {
        builder.ToTable("integration_event_outbox");

        builder.HasKey(e => e.Id);

        builder.Property(e => e.TenantId)
            .IsRequired();

        builder.Property(e => e.EventType)
            .HasMaxLength(256)
            .IsRequired();

        builder.Property(e => e.Payload)
            .IsRequired();

        builder.Property(e => e.CreatedAt)
            .IsRequired();

        builder.Property(e => e.Error)
            .HasMaxLength(4000);

        builder.HasIndex(e => new { e.ProcessedAt, e.CreatedAt })
            .HasFilter("\"ProcessedAt\" IS NULL");

        builder.HasIndex(e => e.TenantId);
    }
}
