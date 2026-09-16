namespace Finanzas.SharedKernel.Time;

public static class TimeProviderExtensions
{
    public static DateOnly Hoy(this TimeProvider clock) => DateOnly.FromDateTime(clock.GetLocalNow().DateTime);

    public static DateTime AhoraUtc(this TimeProvider clock) => clock.GetUtcNow().UtcDateTime;
}
