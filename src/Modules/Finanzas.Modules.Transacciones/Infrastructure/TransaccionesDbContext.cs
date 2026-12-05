using Finanzas.Modules.Transacciones.Domain;
using Finanzas.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Finanzas.Modules.Transacciones.Infrastructure;

internal sealed class TransaccionesDbContext(DbContextOptions<TransaccionesDbContext> options) : DbContext(options)
{
    public DbSet<Transaccion> Transacciones => Set<Transaccion>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) =>
        configurationBuilder.UseFinanzasConventions();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(TransaccionesDbContext).Assembly);
}

internal sealed class TransaccionConfiguration : IEntityTypeConfiguration<Transaccion>
{
    public void Configure(EntityTypeBuilder<Transaccion> builder)
    {
        builder.ToTable("trx_transacciones");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Tipo).IsRequired();
        builder.Property(x => x.FechaTransaccion).IsRequired();
        builder.Property(x => x.FechaRegistro).HasConversion<UtcDateTimeConverter>().IsRequired();
        builder.Property(x => x.FechaModificacion).HasConversion<UtcDateTimeConverter>();
        builder.Property(x => x.Monto).HasPrecision(18, 2);
        builder.Property(x => x.NumeroTarjeta).HasMaxLength(TarjetaCredito.LongitudEnmascarada);
        builder.Property(x => x.Comentario).HasMaxLength(Transaccion.ComentarioMaxLength);
        builder.Property(x => x.Estado).IsRequired();

        builder.HasIndex(x => new { x.UsuarioId, x.FechaTransaccion });
        builder.HasIndex(x => new { x.Tipo, x.ConceptoId });
        builder.HasIndex(x => x.FechaTransaccion);
    }
}
