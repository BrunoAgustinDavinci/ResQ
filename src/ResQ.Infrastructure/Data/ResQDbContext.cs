using Microsoft.EntityFrameworkCore;
using ResQ.Domain.Entities;

namespace ResQ.Infrastructure.Data;

public class ResQDbContext : DbContext
{
    public ResQDbContext(DbContextOptions<ResQDbContext> options) : base(options)
    {
    }

    // DbSets
    public DbSet<Usuario> Usuario { get; set; }
    public DbSet<Rol> Rol { get; set; }
    public DbSet<Formulario> Formulario { get; set; }
    public DbSet<Estado> Estado { get; set; }
    public DbSet<Prioridad> Prioridad { get; set; }
    public DbSet<Entidad> Entidad { get; set; }
    public DbSet<Grupo> Grupo { get; set; }
    public DbSet<Criterio> Criterio { get; set; }
    public DbSet<FormularioCriterio> FormularioCriterio { get; set; }
    public DbSet<Adjunto> Adjunto { get; set; }
    public DbSet<Historial> Historial { get; set; }
    public DbSet<HistorialDetalle> HistorialDetalle { get; set; }
    public DbSet<LogSistema> LogsSistema { get; set; }
    public DbSet<TokenAutenticacion> TokensAutenticacion { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Aplicar todas las configuraciones del ensamblado
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ResQDbContext).Assembly);

        // Configuración de la tabla intermedia FormularioCriterio
        modelBuilder.Entity<FormularioCriterio>()
            .HasKey(fc => new { fc.IdFormulario, fc.IdCriterio });

        modelBuilder.Entity<FormularioCriterio>()
            .HasOne(fc => fc.Formulario)
            .WithMany(f => f.FormularioCriterio)
            .HasForeignKey(fc => fc.IdFormulario);

        modelBuilder.Entity<FormularioCriterio>()
            .HasOne(fc => fc.Criterio)
            .WithMany(c => c.FormularioCriterio)
            .HasForeignKey(fc => fc.IdCriterio);
    }
}
