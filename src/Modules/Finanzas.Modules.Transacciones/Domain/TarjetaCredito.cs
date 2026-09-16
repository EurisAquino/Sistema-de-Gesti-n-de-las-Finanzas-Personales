namespace Finanzas.Modules.Transacciones.Domain;

/// <summary>
/// Reglas del número de tarjeta. Por seguridad (PCI DSS) nunca se persiste el número completo,
/// solo su versión enmascarada con los últimos 4 dígitos.
/// </summary>
internal static class TarjetaCredito
{
    public const int LongitudMinima = 13;
    public const int LongitudMaxima = 19;
    public const int LongitudEnmascarada = 19;

    public static bool EsValida(string? numero)
    {
        if (string.IsNullOrWhiteSpace(numero) || numero.Any(c => !char.IsAsciiDigit(c) && c is not (' ' or '-')))
        {
            return false;
        }

        var digitos = Normalizar(numero);
        return digitos.Length is >= LongitudMinima and <= LongitudMaxima && CumpleLuhn(digitos);
    }

    public static string Enmascarar(string numero)
    {
        if (!EsValida(numero))
        {
            throw new ArgumentException("El número de tarjeta no es válido.", nameof(numero));
        }

        return $"**** **** **** {Normalizar(numero)[^4..]}";
    }

    private static string Normalizar(string numero) => string.Concat(numero.Where(char.IsAsciiDigit));

    private static bool CumpleLuhn(string digitos)
    {
        var suma = 0;
        var duplicar = false;

        for (var i = digitos.Length - 1; i >= 0; i--)
        {
            var digito = digitos[i] - '0';
            if (duplicar)
            {
                digito *= 2;
                if (digito > 9)
                {
                    digito -= 9;
                }
            }

            suma += digito;
            duplicar = !duplicar;
        }

        return suma % 10 == 0;
    }
}
