using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

namespace Finanzas.SharedKernel.Persistence;

/// <summary>MySQL no guarda el tipo de fecha; se marca como UTC al leer para serializarla correctamente.</summary>
public sealed class UtcDateTimeConverter() : ValueConverter<DateTime, DateTime>(
    value => value,
    value => DateTime.SpecifyKind(value, DateTimeKind.Utc));
