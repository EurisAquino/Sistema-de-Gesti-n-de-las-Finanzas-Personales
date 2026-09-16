using Finanzas.Modules.Catalogos.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Finanzas.Modules.Catalogos.Infrastructure.Configurations;

internal abstract class CatalogoSimpleConfiguration<T> : IEntityTypeConfiguration<T>
    where T : CatalogoSimple
{
    protected abstract string Tabla { get; }

    /// <summary>Valores iniciales; el identificador corresponde a la posición (base 1).</summary>
    protected abstract IReadOnlyList<string> ValoresIniciales { get; }

    public void Configure(EntityTypeBuilder<T> builder)
    {
        builder.ToTable(Tabla);
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Descripcion).HasMaxLength(CatalogoSimple.DescripcionMaxLength).IsRequired();
        builder.Property(x => x.Activo).IsRequired();
        // La descripción es única por usuario financiero propietario; entre globales y personales la unicidad la valida el caso de uso.
        builder.HasIndex(x => new { x.PropietarioUsuarioId, x.Descripcion }).IsUnique();
        builder.HasIndex(x => x.PropietarioCuentaId);
        builder.HasIndex(x => x.CreadoPorCuentaId);

        builder.HasData(ValoresIniciales.Select((descripcion, indice) =>
            new { Id = indice + 1, Descripcion = descripcion, Activo = true }));
    }
}

internal sealed class TipoEgresoConfiguration : CatalogoSimpleConfiguration<TipoEgreso>
{
    public static class Ids
    {
        public const int Gasto = 1;
    }

    protected override string Tabla => "cat_tipos_egreso";

    protected override IReadOnlyList<string> ValoresIniciales => ["Gasto", "Inversión", "Costo", "Ahorro"];
}

internal sealed class TipoIngresoConfiguration : CatalogoSimpleConfiguration<TipoIngreso>
{
    public static class Ids
    {
        public const int SalarioBase = 1;
        public const int Bonificacion = 4;
    }

    protected override string Tabla => "cat_tipos_ingreso";

    protected override IReadOnlyList<string> ValoresIniciales => ["Salario Base", "Horas Extras", "Comisiones", "Bonificación"];
}

internal sealed class RenglonEgresoConfiguration : CatalogoSimpleConfiguration<RenglonEgreso>
{
    public static class Ids
    {
        public const int Comida = 1;
        public const int Combustible = 2;
    }

    protected override string Tabla => "cat_renglones_egreso";

    protected override IReadOnlyList<string> ValoresIniciales =>
        ["Comida", "Combustible", "Recreación", "Vivienda", "Salud", "Educación", "Transporte", "Servicios"];
}

internal sealed class TipoPagoConfiguration : CatalogoSimpleConfiguration<TipoPago>
{
    public static class Ids
    {
        public const int Efectivo = 1;
        public const int TarjetaCredito = 2;
        public const int TarjetaDebito = 3;
    }

    protected override string Tabla => "cat_tipos_pago";

    protected override IReadOnlyList<string> ValoresIniciales =>
        ["Efectivo", "Tarjeta de Crédito", "Tarjeta de Débito", "Cheque", "Transferencia"];
}
