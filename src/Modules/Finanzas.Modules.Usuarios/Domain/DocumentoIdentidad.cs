using Finanzas.Modules.Usuarios.Contracts;

namespace Finanzas.Modules.Usuarios.Domain;

/// <summary>
/// Documento de identidad dominicano: cédula (11 dígitos) para personas físicas
/// y RNC (9 dígitos) para personas jurídicas. Se aceptan guiones y espacios como separadores.
/// </summary>
internal static class DocumentoIdentidad
{
    public const int LongitudCedula = 11;
    public const int LongitudRnc = 9;

    public static string Normalizar(string valor) => string.Concat(valor.Where(char.IsAsciiDigit));

    public static bool EsValido(string? valor, TipoPersona tipoPersona)
    {
        if (string.IsNullOrWhiteSpace(valor) || valor.Any(c => !char.IsAsciiDigit(c) && c is not ('-' or ' ')))
        {
            return false;
        }

        var digitos = Normalizar(valor).Length;
        return tipoPersona switch
        {
            TipoPersona.Fisica => digitos == LongitudCedula,
            TipoPersona.Juridica => digitos == LongitudRnc,
            _ => false
        };
    }
}
