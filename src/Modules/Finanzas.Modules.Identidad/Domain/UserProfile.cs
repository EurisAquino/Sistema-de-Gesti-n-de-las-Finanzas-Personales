namespace Finanzas.Modules.Identidad.Domain;

/// <summary>
/// Datos de negocio de una cuenta. Se mantiene separado de la identidad (credenciales, hash, lockout)
/// con una relación 1:1 por <see cref="UserId"/>.
/// </summary>
internal sealed class UserProfile
{
    public const int FirstNameMaxLength = 100;
    public const int LastNameMaxLength = 100;
    public const int PhoneMaxLength = 30;

    private UserProfile()
    {
    }

    public Guid Id { get; private set; }

    public Guid UserId { get; private set; }

    public string FirstName { get; private set; } = string.Empty;

    public string LastName { get; private set; } = string.Empty;

    public string? Phone { get; private set; }

    public DateTime CreatedAt { get; private set; }

    public DateTime UpdatedAt { get; private set; }

    public static UserProfile Create(Guid userId, string firstName, string lastName, string? phone, DateTime nowUtc)
    {
        if (userId == Guid.Empty)
        {
            throw new ArgumentException("El perfil debe pertenecer a un usuario.", nameof(userId));
        }

        var profile = new UserProfile { Id = Guid.CreateVersion7(), UserId = userId, CreatedAt = EnsureUtc(nowUtc) };
        profile.Update(firstName, lastName, phone, nowUtc);
        return profile;
    }

    public void Update(string firstName, string lastName, string? phone, DateTime nowUtc)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(firstName);
        ArgumentException.ThrowIfNullOrWhiteSpace(lastName);

        FirstName = firstName.Trim();
        LastName = lastName.Trim();
        Phone = string.IsNullOrWhiteSpace(phone) ? null : phone.Trim();
        UpdatedAt = EnsureUtc(nowUtc);
    }

    private static DateTime EnsureUtc(DateTime value) =>
        value.Kind == DateTimeKind.Utc
            ? value
            : throw new ArgumentException("Las fechas del perfil se registran en UTC.", nameof(value));
}
