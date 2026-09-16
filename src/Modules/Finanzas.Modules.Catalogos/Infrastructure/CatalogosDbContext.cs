using Finanzas.Modules.Catalogos.Domain;
using Microsoft.EntityFrameworkCore;

namespace Finanzas.Modules.Catalogos.Infrastructure;

internal sealed class CatalogosDbContext(DbContextOptions<CatalogosDbContext> options) : DbContext(options)
{
    public DbSet<TipoEgreso> TiposEgreso => Set<TipoEgreso>();

    public DbSet<TipoIngreso> TiposIngreso => Set<TipoIngreso>();

    public DbSet<RenglonEgreso> RenglonesEgreso => Set<RenglonEgreso>();

    public DbSet<TipoPago> TiposPago => Set<TipoPago>();

    public DbSet<Egreso> Egresos => Set<Egreso>();

    public DbSet<Ingreso> Ingresos => Set<Ingreso>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(CatalogosDbContext).Assembly);
}
