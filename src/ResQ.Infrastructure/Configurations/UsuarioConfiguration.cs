using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ResQ.Domain.Entities;

namespace ResQ.Infrastructure.Configurations;

public class UsuarioConfiguration : IEntityTypeConfiguration<Usuario>
{
    public void Configure(EntityTypeBuilder<Usuario> builder)
    {
        builder.ToTable("Usuario");

        builder.HasKey(u => u.Id);

        builder.Property(u => u.Nombre)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(u => u.Apellido)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(u => u.Mail)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(u => u.Contraseña)
            .IsRequired()
            .HasMaxLength(255);

        builder.Property(u => u.FechaDeIngreso)
            .IsRequired();

        builder.HasOne(u => u.Rol)
            .WithMany(r => r.Usuarios)
            .HasForeignKey(u => u.IdRol)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Ignore(u => u.NombreCompleto);
    }
}
