using Finanzas.Modules.Identidad.Domain;
using Finanzas.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Finanzas.Modules.Identidad.Infrastructure.Configurations;

internal sealed class AuditLogConfiguration : IEntityTypeConfiguration<AuditLog>
{
    public void Configure(EntityTypeBuilder<AuditLog> builder)
    {
        builder.ToTable("idn_audit_logs");
        builder.HasKey(a => a.Id);
        builder.Property(a => a.Id).ValueGeneratedNever();
        builder.Property(a => a.Action).HasMaxLength(AuditLog.ActionMaxLength).IsRequired();
        builder.Property(a => a.TimestampUtc).HasConversion<UtcDateTimeConverter>().IsRequired();
        builder.Property(a => a.OldValue).HasMaxLength(AuditLog.ValueMaxLength);
        builder.Property(a => a.NewValue).HasMaxLength(AuditLog.ValueMaxLength);
        builder.Property(a => a.Metadata).HasMaxLength(AuditLog.ValueMaxLength);

        // Sin claves foráneas: la auditoría se conserva aunque la cuenta se elimine.
        builder.HasIndex(a => new { a.TargetUserId, a.TimestampUtc });
        builder.HasIndex(a => a.ActorUserId);
        builder.HasIndex(a => new { a.Action, a.TimestampUtc });
    }
}
