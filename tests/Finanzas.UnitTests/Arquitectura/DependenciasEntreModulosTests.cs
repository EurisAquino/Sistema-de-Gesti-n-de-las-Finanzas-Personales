using System.Reflection;
using Finanzas.Modules.Catalogos;
using Finanzas.Modules.Cortes;
using Finanzas.Modules.Identidad;
using Finanzas.Modules.Transacciones;
using Finanzas.Modules.Usuarios;

namespace Finanzas.UnitTests.Arquitectura;

/// <summary>Protege los límites del monolito modular: cada módulo solo puede depender de los módulos permitidos.</summary>
public sealed class DependenciasEntreModulosTests
{
    private static readonly Dictionary<string, Assembly> Modulos = new()
    {
        ["Identidad"] = typeof(IdentidadModule).Assembly,
        ["Catalogos"] = typeof(CatalogosModule).Assembly,
        ["Usuarios"] = typeof(UsuariosModule).Assembly,
        ["Transacciones"] = typeof(TransaccionesModule).Assembly,
        ["Cortes"] = typeof(CortesModule).Assembly
    };

    public static TheoryData<string, string[]> DependenciasPermitidas => new()
    {
        { "Identidad", [] },
        { "Catalogos", ["Identidad", "Usuarios"] },
        { "Usuarios", ["Identidad"] },
        { "Transacciones", ["Catalogos", "Usuarios"] },
        { "Cortes", ["Identidad", "Usuarios", "Transacciones"] }
    };

    [Theory]
    [MemberData(nameof(DependenciasPermitidas))]
    public void Un_modulo_solo_referencia_los_modulos_permitidos(string modulo, string[] permitidos)
    {
        const string prefijo = "Finanzas.Modules.";

        var referencias = Modulos[modulo].GetReferencedAssemblies()
            .Select(a => a.Name!)
            .Where(nombre => nombre.StartsWith(prefijo, StringComparison.Ordinal))
            .Select(nombre => nombre[prefijo.Length..]);

        referencias.Should().BeSubsetOf(permitidos);
    }
}
