using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ResQ.Domain.Entities;

namespace ResQ.Infrastructure.Configurations;

public class FormularioConfiguration : IEntityTypeConfiguration<Formulario>
{
    public void Configure(EntityTypeBuilder<Formulario> builder)
    {
        builder.ToTable("Formulario");

        builder.HasKey(f => f.Id);

        builder.Property(f => f.NombreSolicitante)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(f => f.MailSolicitante)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(f => f.TelefonoSolicitante)
            .IsRequired()
            .HasMaxLength(20);

        builder.Property(f => f.NombreMenor)
            .HasMaxLength(100);

        builder.Property(f => f.DNI)
            .HasMaxLength(20);

        builder.Property(f => f.Calle)
            .HasMaxLength(100);

        builder.Property(f => f.Altura)
            .IsRequired()
            .HasMaxLength(10);

        builder.Property(f => f.CodigoPostal)
            .IsRequired()
            .HasMaxLength(10);

        builder.Property(f => f.FechaCarga)
            .IsRequired()
            .HasDefaultValueSql("GETDATE()");

        builder.HasOne(f => f.Entidad)
            .WithMany(e => e.Formularios)
            .HasForeignKey(f => f.EntidadId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(f => f.Estado)
            .WithMany(e => e.Formularios)
            .HasForeignKey(f => f.IdEstado)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(f => f.UsuarioResponsable)
            .WithMany(u => u.FormulariosResponsable)
            .HasForeignKey(f => f.IdUsuarioResponsable)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasOne(f => f.Prioridad)
            .WithMany(p => p.Formularios)
            .HasForeignKey(f => f.IdPrioridad)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
