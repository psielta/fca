using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TodoApp.Domain.Entities;

namespace TodoApp.Infrastructure.Data.Configurations;

public class ProcessedClientEventConfiguration : IEntityTypeConfiguration<ProcessedClientEvent>
{
    public void Configure(EntityTypeBuilder<ProcessedClientEvent> builder)
    {
        builder.ToTable("processed_client_events");

        builder.HasKey(x => x.EventId);

        builder.Property(x => x.EventId)
            .ValueGeneratedNever();

        builder.Property(x => x.ClientId)
            .IsRequired();

        builder.Property(x => x.TenantId)
            .IsRequired();

        builder.Property(x => x.EventType)
            .HasMaxLength(256)
            .IsRequired();

        builder.Property(x => x.ProcessedAt)
            .IsRequired();

        // Indexes for querying by tenant and client
        builder.HasIndex(x => x.TenantId)
            .HasDatabaseName("ix_processed_client_events_tenant");

        builder.HasIndex(x => x.ClientId)
            .HasDatabaseName("ix_processed_client_events_client");
    }
}
