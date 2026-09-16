using Finanzas.Modules.Catalogos.Domain;
using Finanzas.Modules.Catalogos.Infrastructure;
using Finanzas.SharedKernel.Results;
using Microsoft.EntityFrameworkCore;

namespace Finanzas.Modules.Catalogos.Features.Shared;

internal static class ReferenciasCatalogo
{
    /// <summary>
    /// Verifica que el catálogo referenciado exista, sea visible para el usuario financiero propietario del registro y esté
    /// activo. Un catálogo personal de otro usuario se trata como inexistente. Se tolera un valor inactivo cuando es el que
    /// ya tenía asignado el registro, para no bloquear otras ediciones.
    /// </summary>
    public static async Task<Error?> ValidarReferenciaAsync<T>(
        this CatalogosDbContext db, int id, int? idActual, int? propietarioUsuarioId, CancellationToken cancellationToken)
        where T : CatalogoSimple, ICatalogoSimple<T>
    {
        var activo = await db.Set<T>()
            .VisiblesPara(propietarioUsuarioId)
            .Where(x => x.Id == id)
            .Select(x => (bool?)x.Activo)
            .FirstOrDefaultAsync(cancellationToken);

        return activo switch
        {
            null => Error.BusinessRule("catalogos.referencia_no_encontrada", $"No existe un {T.NombreSingular} con el identificador {id}."),
            false when id != idActual => Error.BusinessRule("catalogos.referencia_inactiva", $"El {T.NombreSingular} seleccionado está inactivo."),
            _ => null
        };
    }
}
