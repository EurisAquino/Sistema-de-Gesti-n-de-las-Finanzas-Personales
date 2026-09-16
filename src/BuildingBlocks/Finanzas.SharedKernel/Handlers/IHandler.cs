using System.Reflection;
using Microsoft.Extensions.DependencyInjection;

namespace Finanzas.SharedKernel.Handlers;

/// <summary>Marca un caso de uso (slice) para su registro automático en el contenedor.</summary>
public interface IHandler;

public static class HandlerRegistration
{
    public static IServiceCollection AddHandlersFromAssembly(this IServiceCollection services, Assembly assembly)
    {
        var handlers = assembly.GetTypes().Where(type =>
            type is { IsClass: true, IsAbstract: false, IsGenericTypeDefinition: false } &&
            typeof(IHandler).IsAssignableFrom(type));

        foreach (var handler in handlers)
        {
            services.AddScoped(handler);
        }

        return services;
    }
}
