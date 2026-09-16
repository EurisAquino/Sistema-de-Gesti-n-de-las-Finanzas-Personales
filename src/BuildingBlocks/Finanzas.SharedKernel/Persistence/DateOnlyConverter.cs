using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Finanzas.SharedKernel.Persistence;

/// <summary>
/// El proveedor MySql.EntityFrameworkCore materializa las columnas DATE como <see cref="DateTime"/>;
/// esta conversión permite usar <see cref="DateOnly"/> en el dominio.
/// </summary>
public sealed class DateOnlyConverter() : ValueConverter<DateOnly, DateTime>(
    fecha => fecha.ToDateTime(TimeOnly.MinValue),
    fecha => DateOnly.FromDateTime(fecha));

public static class ModelConventionsExtensions
{
    public static ModelConfigurationBuilder UseFinanzasConventions(this ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<DateOnly>().HaveConversion<DateOnlyConverter>().HaveColumnType("date");
        return configurationBuilder;
    }
}
