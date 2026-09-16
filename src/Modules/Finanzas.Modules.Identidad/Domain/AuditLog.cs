using System.Text.Json;

namespace Finanzas.Modules.Identidad.Domain;

/// <summary>Registro inmutable de una acción administrativa sobre una cuenta.</summary>
internal sealed class AuditLog
{
    public const int ActionMaxLength = 50;
    public const int ValueMaxLength = 2000;

    /// <summary>
    /// Fragmentos de clave que nunca pueden auditarse (contraseñas, hashes, security stamps, tokens, cookies, secretos).
    /// Es una defensa adicional: los casos de uso ya construyen los valores solo con datos seguros.
    /// </summary>
    private static readonly string[] ClavesProhibidas = ["password", "hash", "securitystamp", "token", "cookie", "secret"];

    private AuditLog()
    {
    }

    public Guid Id { get; private set; }

    /// <summary>Quién ejecutó la acción; <c>null</c> para procesos del sistema (seed).</summary>
    public Guid? ActorUserId { get; private set; }

    public Guid? TargetUserId { get; private set; }

    public string Action { get; private set; } = string.Empty;

    public DateTime TimestampUtc { get; private set; }

    /// <summary>Valores previos en JSON.</summary>
    public string? OldValue { get; private set; }

    /// <summary>Valores nuevos en JSON.</summary>
    public string? NewValue { get; private set; }

    /// <summary>Información adicional segura en JSON.</summary>
    public string? Metadata { get; private set; }

    public static AuditLog Create(
        string action,
        Guid? actorUserId,
        Guid? targetUserId,
        DateTime timestampUtc,
        IReadOnlyDictionary<string, string?>? oldValue = null,
        IReadOnlyDictionary<string, string?>? newValue = null,
        IReadOnlyDictionary<string, string?>? metadata = null)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(action);
        ArgumentOutOfRangeException.ThrowIfGreaterThan(action.Length, ActionMaxLength, nameof(action));
        if (timestampUtc.Kind != DateTimeKind.Utc)
        {
            throw new ArgumentException("La fecha de auditoría debe estar en UTC.", nameof(timestampUtc));
        }

        return new AuditLog
        {
            Id = Guid.CreateVersion7(),
            Action = action,
            ActorUserId = actorUserId,
            TargetUserId = targetUserId,
            TimestampUtc = timestampUtc,
            OldValue = Serializar(oldValue, nameof(oldValue)),
            NewValue = Serializar(newValue, nameof(newValue)),
            Metadata = Serializar(metadata, nameof(metadata))
        };
    }

    public static bool EsClaveProhibida(string clave) =>
        ClavesProhibidas.Any(fragmento => clave.Contains(fragmento, StringComparison.OrdinalIgnoreCase));

    private static string? Serializar(IReadOnlyDictionary<string, string?>? valores, string parametro)
    {
        if (valores is null || valores.Count == 0)
        {
            return null;
        }

        var prohibida = valores.Keys.FirstOrDefault(EsClaveProhibida);
        if (prohibida is not null)
        {
            throw new ArgumentException($"La clave '{prohibida}' contiene información sensible y no puede auditarse.", parametro);
        }

        var json = JsonSerializer.Serialize(valores);
        return json.Length <= ValueMaxLength
            ? json
            : throw new ArgumentException($"El valor auditado excede {ValueMaxLength} caracteres.", parametro);
    }
}

/// <summary>Acciones administrativas auditadas.</summary>
internal static class AuditActions
{
    public const string UserCreated = "USER_CREATED";
    public const string UserUpdated = "USER_UPDATED";
    public const string UserCredentialsUpdated = "USER_CREDENTIALS_UPDATED";
    public const string UserRoleChanged = "USER_ROLE_CHANGED";
    public const string UserPasswordReset = "USER_PASSWORD_RESET";
    public const string UserActivated = "USER_ACTIVATED";
    public const string UserDeactivated = "USER_DEACTIVATED";
    public const string UserDeleted = "USER_DELETED";
    public const string UserFinanceLinkChanged = "USER_FINANCE_LINK_CHANGED";
}
