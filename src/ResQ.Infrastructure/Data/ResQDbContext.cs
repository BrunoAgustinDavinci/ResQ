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
    public DbSet<Comentario> Comentario { get; set; }
    public DbSet<Turno> Turno { get; set; }
    public DbSet<Notificacion> Notificacion { get; set; }
    public DbSet<GrupoFamiliar> GrupoFamiliar { get; set; }
    public DbSet<FormularioExterno> FormularioExterno { get; set; }
    public DbSet<FormularioExternoCriterio> FormularioExternoCriterio { get; set; }
    // El nombre de la propiedad DbSet define el nombre de la tabla cuando no hay
    // un ToTable() explicito. Van en singular como el resto del modelo.
    public DbSet<LogSistema> LogSistema { get; set; }
    public DbSet<TokenAutenticacion> TokenAutenticacion { get; set; }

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

        // ---------------------------------------------------------------------
        // Claves foraneas restantes.
        //
        // El modelo nombra las FK como IdUsuario, IdFormulario, etc., pero la
        // convencion de EF Core busca UsuarioId, FormularioId. Al no encontrarlas
        // no reconoce la propiedad como FK: crea una columna sombra con el nombre
        // que espera y genera SQL contra una columna que no existe en la base
        // ("Invalid column name 'UsuarioId'").
        //
        // Usuario, Formulario y FormularioCriterio ya estaban mapeados. Estas son
        // las que faltaban.
        // ---------------------------------------------------------------------

        modelBuilder.Entity<Adjunto>()
            .HasOne(a => a.Formulario)
            .WithMany(f => f.Adjunto)
            .HasForeignKey(a => a.IdFormulario)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Criterio>()
            .HasOne(c => c.Grupo)
            .WithMany(g => g.Criterios)
            .HasForeignKey(c => c.IdGrupo)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Historial>()
            .HasOne(h => h.Formulario)
            .WithMany(f => f.Historial)
            .HasForeignKey(h => h.IdFormulario)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Historial>()
            .HasOne(h => h.Usuario)
            .WithMany(u => u.Historiales)
            .HasForeignKey(h => h.IdUsuario)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Formulario>()
            .HasOne(f => f.GrupoFamiliar)
            .WithMany(g => g.Formularios)
            .HasForeignKey(f => f.IdGrupoFamiliar)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Notificacion>()
            .HasOne(n => n.Usuario)
            .WithMany()
            .HasForeignKey(n => n.IdUsuario)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Turno>()
            .HasOne(t => t.Formulario)
            .WithMany()
            .HasForeignKey(t => t.IdFormulario)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Turno>()
            .HasOne(t => t.Usuario)
            .WithMany()
            .HasForeignKey(t => t.IdUsuario)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Comentario>()
            .HasOne(c => c.Formulario)
            .WithMany()
            .HasForeignKey(c => c.IdFormulario)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<Comentario>()
            .HasOne(c => c.Usuario)
            .WithMany()
            .HasForeignKey(c => c.IdUsuario)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<HistorialDetalle>()
            .HasOne(hd => hd.Historial)
            .WithMany(h => h.HistorialDetalles)
            .HasForeignKey(hd => hd.IdHistorial)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<LogSistema>()
            .HasOne(l => l.Usuario)
            .WithMany(u => u.Logs)
            .HasForeignKey(l => l.IdUsuario)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<TokenAutenticacion>()
            .HasOne(t => t.Usuario)
            .WithMany(u => u.Tokens)
            .HasForeignKey(t => t.IdUsuario)
            .OnDelete(DeleteBehavior.Restrict);

        // FORM-EXT: staging de casos externos. Restrict en todo para que borrar un
        // maestro o un caso nunca se lleve puesto el pedido original.
        modelBuilder.Entity<FormularioExternoCriterio>()
            .HasKey(x => new { x.IdFormularioExterno, x.IdCriterio });

        modelBuilder.Entity<FormularioExternoCriterio>()
            .HasOne(x => x.FormularioExterno)
            .WithMany(f => f.Criterios)
            .HasForeignKey(x => x.IdFormularioExterno)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<FormularioExternoCriterio>()
            .HasOne(x => x.Criterio)
            .WithMany()
            .HasForeignKey(x => x.IdCriterio)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<FormularioExterno>()
            .HasOne(f => f.Entidad)
            .WithMany()
            .HasForeignKey(f => f.EntidadId)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<FormularioExterno>()
            .HasOne(f => f.UsuarioRevisor)
            .WithMany()
            .HasForeignKey(f => f.IdUsuarioRevisor)
            .OnDelete(DeleteBehavior.Restrict);

        modelBuilder.Entity<FormularioExterno>()
            .HasOne(f => f.FormularioCreado)
            .WithMany()
            .HasForeignKey(f => f.IdFormularioCreado)
            .OnDelete(DeleteBehavior.Restrict);

        // EST-AUTO: Estado se referencia a si mismo (destino de la transicion
        // automatica). WithMany() sin nav inversa: ningun Estado necesita saber
        // quienes lo apuntan como destino.
        modelBuilder.Entity<Estado>()
            .HasOne(e => e.EstadoDestinoAutoTransicion)
            .WithMany()
            .HasForeignKey(e => e.IdEstadoDestinoAutoTransicion)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
