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

        // Campos encriptados con AES-256 en la capa de aplicacion (EncryptionService).
        // No llevan HasMaxLength: guardan un ciphertext en Base64 cuyo largo depende
        // del tamano de bloque del algoritmo y no del dato original. Si se limitara
        // el largo aca, EF Core enviaria el parametro dimensionado al valor viejo y
        // SQL Server rechazaria el INSERT por truncamiento, aun con columna nvarchar(max).
        builder.Property(f => f.NombreSolicitante)
            .IsRequired()
            .HasColumnType("nvarchar(max)");

        builder.Property(f => f.MailSolicitante)
            .IsRequired()
            .HasColumnType("nvarchar(max)");

        builder.Property(f => f.TelefonoSolicitante)
            .IsRequired()
            .HasColumnType("nvarchar(max)");

        builder.Property(f => f.NombreMenor)
            .HasColumnType("nvarchar(max)");

        builder.Property(f => f.DNI)
            .HasColumnType("nvarchar(max)");

        builder.Property(f => f.Calle)
            .HasColumnType("nvarchar(max)");

        builder.Property(f => f.Altura)
            .IsRequired()
            .HasColumnType("nvarchar(max)");

        builder.Property(f => f.CodigoPostal)
            .IsRequired()
            .HasColumnType("nvarchar(max)");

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
