using Finanzas.Modules.Identidad.Domain;
using Finanzas.Modules.Identidad.Infrastructure.Identity;
using Finanzas.SharedKernel.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Finanzas.Modules.Identidad.Infrastructure.Configurations;

internal sealed class UserProfileConfiguration : IEntityTypeConfiguration<UserProfile>
{
    public void Configure(EntityTypeBuilder<UserProfile> builder)
    {
        builder.ToTable("idn_user_profiles");
        builder.HasKey(p => p.Id);
        builder.Property(p => p.Id).ValueGeneratedNever();
        builder.Property(p => p.FirstName).HasMaxLength(UserProfile.FirstNameMaxLength).IsRequired();
        builder.Property(p => p.LastName).HasMaxLength(UserProfile.LastNameMaxLength).IsRequired();
        builder.Property(p => p.Phone).HasMaxLength(UserProfile.PhoneMaxLength);
        builder.Property(p => p.CreatedAt).HasConversion<UtcDateTimeConverter>().IsRequired();
        builder.Property(p => p.UpdatedAt).HasConversion<UtcDateTimeConverter>().IsRequired();

        // Relación 1:1 con la cuenta de Identity: un perfil por usuario y se elimina junto con la cuenta.
        builder.HasOne<ApplicationUser>()
            .WithOne()
            .HasForeignKey<UserProfile>(p => p.UserId)
            .OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(p => p.UserId).IsUnique();
        builder.HasIndex(p => new { p.LastName, p.FirstName });
    }
}
