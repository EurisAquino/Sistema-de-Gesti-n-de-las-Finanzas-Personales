using Finanzas.Modules.Catalogos.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Finanzas.Modules.Catalogos.Infrastructure.Configurations;

internal sealed class EgresoConfiguration : IEntityTypeConfiguration<Egreso>
{
    public void Configure(EntityTypeBuilder<Egreso> builder)
    {
        builder.ToTable("cat_egresos");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Descripcion).HasMaxLength(Egreso.DescripcionMaxLength).IsRequired();
        builder.Property(x => x.Activo).IsRequired();
        builder.HasIndex(x => new { x.PropietarioUsuarioId, x.Descripcion }).IsUnique();
        builder.HasIndex(x => x.PropietarioCuentaId);
        builder.HasIndex(x => x.CreadoPorCuentaId);

        builder.HasOne(x => x.TipoEgreso).WithMany().HasForeignKey(x => x.TipoEgresoId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.RenglonEgreso).WithMany().HasForeignKey(x => x.RenglonEgresoId).OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(x => x.TipoPagoDefecto).WithMany().HasForeignKey(x => x.TipoPagoDefectoId).OnDelete(DeleteBehavior.Restrict);

        builder.HasData(
            Semilla(1, "Compra supermercado", RenglonEgresoConfiguration.Ids.Comida, TipoPagoConfiguration.Ids.TarjetaCredito),
            Semilla(2, "Compra colmado", RenglonEgresoConfiguration.Ids.Comida, TipoPagoConfiguration.Ids.Efectivo),
            Semilla(3, "Recarga combustible", RenglonEgresoConfiguration.Ids.Combustible, TipoPagoConfiguration.Ids.TarjetaDebito));
    }

    private static object Semilla(int id, string descripcion, int renglonId, int tipoPagoId) => new
    {
        Id = id,
        Descripcion = descripcion,
        TipoEgresoId = TipoEgresoConfiguration.Ids.Gasto,
        RenglonEgresoId = renglonId,
        TipoPagoDefectoId = tipoPagoId,
        Activo = true
    };
}
