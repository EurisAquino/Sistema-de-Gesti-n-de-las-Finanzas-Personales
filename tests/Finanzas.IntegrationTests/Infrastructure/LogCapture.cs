using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace Finanzas.IntegrationTests.Infrastructure;

/// <summary>Captura los mensajes de log de la API para verificar que nunca contienen secretos.</summary>
public sealed class LogCapture : ILoggerProvider
{
    private readonly ConcurrentQueue<string> _entradas = new();

    public string Contenido => string.Join(Environment.NewLine, _entradas);

    public ILogger CreateLogger(string categoryName) => new Logger(categoryName, _entradas);

    public void Dispose()
    {
    }

    private sealed class Logger(string categoria, ConcurrentQueue<string> entradas) : ILogger
    {
        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter) =>
            entradas.Enqueue($"{logLevel} {categoria}: {formatter(state, exception)} {exception}");
    }
}
