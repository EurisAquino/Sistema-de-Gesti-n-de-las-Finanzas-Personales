using Finanzas.Modules.Usuarios.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Finanzas.Modules.Usuarios.Infrastructure;

internal sealed class UsuariosDbContext(DbContextOptions<UsuariosDbContext> options) : DbContext(options)
{
    public DbSet<Usuario> Usuarios => Set<Usuario>();

    protected override void OnModelCreating(ModelBuilder modelBuilder) =>
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(UsuariosDbContext).Assembly);
}

internal sealed class UsuarioConfiguration : IEntityTypeConfiguration<Usuario>
{
    public void Configure(EntityTypeBuilder<Usuario> builder)
    {
        builder.ToTable("usr_usuarios");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Nombre).HasMaxLength(Usuario.NombreMaxLength).IsRequired();
        builder.Property(x => x.Cedula).HasMaxLength(DocumentoIdentidad.LongitudCedula).IsRequired();
        builder.Property(x => x.TipoPersona).IsRequired();
        builder.Property(x => x.LimiteEgresos).HasPrecision(18, 2);
        builder.Property(x => x.DiaCorte).IsRequired();
        builder.Property(x => x.Activo).IsRequired();
        builder.HasIndex(x => x.Cedula).IsUnique();
        builder.HasIndex(x => x.Nombre);
        // Una cuenta de acceso puede ser titular de varios usuarios financieros (sin FK: pertenece a otro módulo).
        builder.HasIndex(x => x.CuentaId);
    }
}
