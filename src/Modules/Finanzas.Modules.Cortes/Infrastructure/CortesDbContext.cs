using Finanzas.Modules.Cortes.Domain;
using Finanzas.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Finanzas.Modules.Cortes.Infrastructure;

internal sealed class CortesDbContext(DbContextOptions<CortesDbContext> options) : DbContext(options)
{
    public DbSet<CorteMensual> Cortes => Set<CorteMensual>();

    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder) =>
        configurationBuilder.UseFinanzasConventions();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(CortesDbContext).Assembly);
}

internal sealed class CorteMensualConfiguration : IEntityTypeConfiguration<CorteMensual>
{
    public void Configure(EntityTypeBuilder<CorteMensual> builder)
    {
        builder.ToTable("cor_cortes_mensuales");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.BalanceInicial).HasPrecision(18, 2);
        builder.Property(x => x.TotalIngresos).HasPrecision(18, 2);
        builder.Property(x => x.TotalEgresos).HasPrecision(18, 2);
        builder.Property(x => x.BalanceAlCorte).HasPrecision(18, 2);
        builder.Property(x => x.FechaProceso).HasConversion<UtcDateTimeConverter>().IsRequired();

        builder.HasIndex(x => new { x.UsuarioId, x.Anio, x.Mes }).IsUnique();
        builder.HasIndex(x => new { x.UsuarioId, x.FechaCorte });
        builder.HasIndex(x => x.FechaCorte);
    }
}
