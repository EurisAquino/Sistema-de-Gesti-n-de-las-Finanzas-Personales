using Finanzas.Modules.Identidad.Domain;
using Finanzas.SharedKernel.Security;

namespace Finanzas.UnitTests.Identidad;

public sealed class AdminProtectionTests
{
    private static readonly Guid Actor = Guid.NewGuid();
    private static readonly Guid Otro = Guid.NewGuid();

    [Fact]
    public void No_se_puede_quitar_el_rol_admin_al_ultimo_administrador_activo()
    {
        var contexto = new AdminOperationContext(Actor, Actor, TargetIsActiveAdmin: true, ActiveAdmins: 1);

        AdminProtection.CanChangeRole(contexto, Roles.User).Should().Be(AdminProtectionErrors.LastAdmin);
    }

    [Fact]
    public void Se_puede_quitar_el_rol_admin_si_quedan_otros_administradores_activos()
    {
        var contexto = new AdminOperationContext(Actor, Otro, TargetIsActiveAdmin: true, ActiveAdmins: 2);

        AdminProtection.CanChangeRole(contexto, Roles.User).Should().BeNull();
    }

    [Fact]
    public void Mantener_el_rol_admin_nunca_se_bloquea()
    {
        var contexto = new AdminOperationContext(Actor, Actor, TargetIsActiveAdmin: true, ActiveAdmins: 1);

        AdminProtection.CanChangeRole(contexto, Roles.Admin).Should().BeNull();
    }

    [Fact]
    public void Un_admin_inactivo_no_cuenta_como_ultimo_administrador()
    {
        var contexto = new AdminOperationContext(Actor, Otro, TargetIsActiveAdmin: false, ActiveAdmins: 1);

        AdminProtection.CanChangeRole(contexto, Roles.User).Should().BeNull();
        AdminProtection.CanDelete(contexto).Should().BeNull();
    }

    [Fact]
    public void Un_administrador_no_puede_desactivarse_a_si_mismo()
    {
        var contexto = new AdminOperationContext(Actor, Actor, TargetIsActiveAdmin: true, ActiveAdmins: 3);

        AdminProtection.CanDeactivate(contexto).Should().Be(AdminProtectionErrors.SelfDeactivation);
    }

    [Fact]
    public void No_se_puede_desactivar_al_ultimo_administrador_activo()
    {
        var contexto = new AdminOperationContext(Actor, Otro, TargetIsActiveAdmin: true, ActiveAdmins: 1);

        AdminProtection.CanDeactivate(contexto).Should().Be(AdminProtectionErrors.LastAdmin);
    }

    [Fact]
    public void No_se_puede_eliminar_al_ultimo_administrador()
    {
        var contexto = new AdminOperationContext(Actor, Otro, TargetIsActiveAdmin: true, ActiveAdmins: 1);

        AdminProtection.CanDelete(contexto).Should().Be(AdminProtectionErrors.LastAdmin);
    }

    [Fact]
    public void Un_administrador_no_puede_eliminarse_a_si_mismo()
    {
        var contexto = new AdminOperationContext(Actor, Actor, TargetIsActiveAdmin: true, ActiveAdmins: 5);

        AdminProtection.CanDelete(contexto).Should().Be(AdminProtectionErrors.SelfDeletion);
    }

    [Fact]
    public void Desactivar_o_eliminar_a_un_usuario_normal_esta_permitido()
    {
        var contexto = new AdminOperationContext(Actor, Otro, TargetIsActiveAdmin: false, ActiveAdmins: 1);

        AdminProtection.CanDeactivate(contexto).Should().BeNull();
        AdminProtection.CanDelete(contexto).Should().BeNull();
    }
}
