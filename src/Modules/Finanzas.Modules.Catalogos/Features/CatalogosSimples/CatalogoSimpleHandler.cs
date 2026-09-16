using FluentValidation;
using Finanzas.Modules.Catalogos.Domain;
using Finanzas.Modules.Catalogos.Features.Shared;
using Finanzas.Modules.Catalogos.Infrastructure;
using Finanzas.SharedKernel.Results;
using Microsoft.EntityFrameworkCore;

namespace Finanzas.Modules.Catalogos.Features.CatalogosSimples;

public sealed record CatalogoSimpleResponse(int Id, string Descripcion, bool Activo, CatalogoAutoria Autoria) : IConAutoria<CatalogoSimpleResponse>
{
    CatalogoSimpleResponse IConAutoria<CatalogoSimpleResponse>.ConAutoria(CatalogoAutoria autoria) => this with { Autoria = autoria };
}

public sealed record GuardarCatalogoSimpleRequest(string Descripcion);

/// <param name="PropietarioCuentaId">Solo para administradores: catálogos de una cuenta concreta.</param>
/// <param name="PropietarioUsuarioId">Solo para administradores: catálogos de un usuario financiero concreto.</param>
public sealed record FiltroCatalogoRequest(string? Buscar, bool? Activo, AlcanceCatalogo? Alcance, Guid? PropietarioCuentaId, int? PropietarioUsuarioId);

internal sealed class GuardarCatalogoSimpleValidator : AbstractValidator<GuardarCatalogoSimpleRequest>
{
    public GuardarCatalogoSimpleValidator()
    {
        RuleFor(x => x.Descripcion)
            .Cascade(CascadeMode.Stop)
            .NotEmpty().WithMessage("La descripción es obligatoria.")
            .MaximumLength(CatalogoSimple.DescripcionMaxLength).WithMessage("La descripción no puede exceder {MaxLength} caracteres.");
    }
}

/// <summary>
/// Casos de uso compartidos por los catálogos de estructura idéntica
/// (tipos de egreso, tipos de ingreso, renglones y tipos de pago), respetando la propiedad de cada registro.
/// </summary>
internal sealed class CatalogoSimpleHandler<T>(CatalogosDbContext db, AccesoCatalogos acceso)
    where T : CatalogoSimple, ICatalogoSimple<T>
{
    public async Task<IReadOnlyList<CatalogoSimpleResponse>> ListarAsync(FiltroCatalogoRequest filtro, CancellationToken cancellationToken)
    {
        var query = await acceso.FiltrarAsync(db.Set<T>().AsNoTracking(), filtro.Alcance, filtro.PropietarioCuentaId, filtro.PropietarioUsuarioId, cancellationToken);

        if (!string.IsNullOrWhiteSpace(filtro.Buscar))
        {
            var texto = filtro.Buscar.Trim();
            query = query.Where(x => x.Descripcion.Contains(texto));
        }

        if (filtro.Activo is { } activo)
        {
            query = query.Where(x => x.Activo == activo);
        }

        var items = await query
            .OrderBy(x => x.Descripcion)
            .Select(x => new CatalogoSimpleResponse(x.Id, x.Descripcion, x.Activo, CatalogoAutoria.De(x.PropietarioCuentaId, x.PropietarioUsuarioId, x.CreadoPorCuentaId)))
            .ToListAsync(cancellationToken);

        return await acceso.CompletarAsync(items, cancellationToken);
    }

    public async Task<Result<CatalogoSimpleResponse>> ObtenerAsync(int id, CancellationToken cancellationToken)
    {
        var entidad = await (await acceso.VisiblesAsync(db.Set<T>().AsNoTracking(), cancellationToken)).FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        return entidad is null ? NoEncontrado(id) : await acceso.CompletarUnoAsync(ToResponse(entidad), cancellationToken);
    }

    public async Task<Result<CatalogoSimpleResponse>> CrearAsync(GuardarCatalogoSimpleRequest request, CancellationToken cancellationToken)
    {
        var propietario = await acceso.PropietarioParaNuevoAsync(cancellationToken);
        if (!propietario.IsSuccess)
        {
            return propietario.Error;
        }

        var descripcion = request.Descripcion.Trim();
        if (await ExisteDescripcionAsync(descripcion, propietario.Value.UsuarioId, excluirId: 0, cancellationToken))
        {
            return Duplicado(descripcion);
        }

        var entidad = T.Crear(descripcion, propietario.Value, acceso.CuentaId);
        db.Set<T>().Add(entidad);
        await db.SaveChangesAsync(cancellationToken);

        return await acceso.CompletarUnoAsync(ToResponse(entidad), cancellationToken);
    }

    public async Task<Result<CatalogoSimpleResponse>> ActualizarAsync(
        int id, GuardarCatalogoSimpleRequest request, CancellationToken cancellationToken)
    {
        var entidad = await (await acceso.VisiblesAsync(db.Set<T>(), cancellationToken)).FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entidad is null)
        {
            return NoEncontrado(id);
        }

        if (await acceso.ValidarModificacionAsync(entidad, cancellationToken) is { } errorAcceso)
        {
            return errorAcceso;
        }

        var descripcion = request.Descripcion.Trim();
        if (await ExisteDescripcionAsync(descripcion, entidad.PropietarioUsuarioId, excluirId: id, cancellationToken))
        {
            return Duplicado(descripcion);
        }

        entidad.Actualizar(descripcion);
        await db.SaveChangesAsync(cancellationToken);

        return await acceso.CompletarUnoAsync(ToResponse(entidad), cancellationToken);
    }

    public async Task<Result> CambiarEstadoAsync(int id, bool activo, CancellationToken cancellationToken)
    {
        var entidad = await (await acceso.VisiblesAsync(db.Set<T>(), cancellationToken)).FirstOrDefaultAsync(x => x.Id == id, cancellationToken);
        if (entidad is null)
        {
            return NoEncontrado(id);
        }

        if (await acceso.ValidarModificacionAsync(entidad, cancellationToken) is { } errorAcceso)
        {
            return errorAcceso;
        }

        entidad.CambiarEstado(activo);
        await db.SaveChangesAsync(cancellationToken);

        return Result.Success();
    }

    /// <summary>La descripción debe ser única entre lo que ve el usuario propietario: sus catálogos y los globales.</summary>
    private Task<bool> ExisteDescripcionAsync(string descripcion, int? propietarioUsuarioId, int excluirId, CancellationToken cancellationToken) =>
        db.Set<T>().VisiblesPara(propietarioUsuarioId).AnyAsync(x => x.Descripcion == descripcion && x.Id != excluirId, cancellationToken);

    private static CatalogoSimpleResponse ToResponse(T entidad) =>
        new(entidad.Id, entidad.Descripcion, entidad.Activo, CatalogoAutoria.De(entidad.PropietarioCuentaId, entidad.PropietarioUsuarioId, entidad.CreadoPorCuentaId));

    private static Error NoEncontrado(int id) =>
        Error.NotFound("catalogos.no_encontrado", $"No existe un {T.NombreSingular} con el identificador {id}.");

    private static Error Duplicado(string descripcion) =>
        Error.Conflict("catalogos.descripcion_duplicada", $"Ya existe un {T.NombreSingular} con la descripción '{descripcion}'.");
}
