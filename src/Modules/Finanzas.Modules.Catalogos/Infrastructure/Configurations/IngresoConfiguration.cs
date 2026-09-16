using Finanzas.Modules.Catalogos.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Finanzas.Modules.Catalogos.Infrastructure.Configurations;

internal sealed class IngresoConfiguration : IEntityTypeConfiguration<Ingreso>
{
    public void Configure(EntityTypeBuilder<Ingreso> builder)
    {
        builder.ToTable("cat_ingresos");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Descripcion).HasMaxLength(Ingreso.DescripcionMaxLength).IsRequired();
        builder.Property(x => x.Institucion).HasMaxLength(Ingreso.InstitucionMaxLength).IsRequired();
        builder.Property(x => x.Activo).IsRequired();
        builder.HasIndex(x => new { x.PropietarioUsuarioId, x.Descripcion }).IsUnique();
        builder.HasIndex(x => x.PropietarioCuentaId);
        builder.HasIndex(x => x.CreadoPorCuentaId);

        builder.HasOne(x => x.TipoIngreso).WithMany().HasForeignKey(x => x.TipoIngresoId).OnDelete(DeleteBehavior.Restrict);

        builder.HasData(
            Semilla(1, "Salario Base Unapec", TipoIngresoConfiguration.Ids.SalarioBase, "UNAPEC"),
            Semilla(2, "Salario Base Consultora AXP", TipoIngresoConfiguration.Ids.SalarioBase, "Consultora AXP"),
            Semilla(3, "Bonificación Consultora", TipoIngresoConfiguration.Ids.Bonificacion, "Consultora AXP"));
    }

    private static object Semilla(int id, string descripcion, int tipoIngresoId, string institucion) => new
    {
        Id = id,
        Descripcion = descripcion,
        TipoIngresoId = tipoIngresoId,
        Institucion = institucion,
        Activo = true
    };
}
