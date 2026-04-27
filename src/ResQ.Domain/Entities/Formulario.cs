using ResQ.Domain.Common;

namespace ResQ.Domain.Entities;

public class Formulario : BaseEntity
{
    // Datos del solicitante
    public string NombreSolicitante { get; set; } = string.Empty;
    public string MailSolicitante { get; set; } = string.Empty;
    public string TelefonoSolicitante { get; set; } = string.Empty;

    // Datos del menor
    public string? NombreMenor { get; set; }
    public string? DNI { get; set; }
    public DateTime? FechaNacimiento { get; set; }
    public int? Edad { get; set; }

    // Domicilio
    public string? Calle { get; set; }
    public string Altura { get; set; } = string.Empty;
    public string CodigoPostal { get; set; } = string.Empty;

    // Datos de la entidad
    public string NombreEntidad { get; set; } = string.Empty;
    public string Identidad { get; set; } = string.Empty;
    public string DireccionEntidad { get; set; } = string.Empty;
    public string TelefonoEntidad { get; set; } = string.Empty;
    public string MailEntidad { get; set; } = string.Empty;

    // Información adicional
    public string? MesaArticulacion { get; set; }
    public string? Comentarios { get; set; }
    public DateTime FechaCarga { get; set; }

    // Foreign Keys
    public int EntidadId { get; set; }
    public int IdEstado { get; set; }
    public int IdUsuarioResponsable { get; set; }
    public int IdPrioridad { get; set; }

    // Navegación
    public virtual Entidad? Entidad { get; set; }
    public virtual Estado? Estado { get; set; }
    public virtual Usuario? UsuarioResponsable { get; set; }
    public virtual Prioridad? Prioridad { get; set; }
    public virtual ICollection<Adjunto> Adjunto { get; set; } = new List<Adjunto>();
    public virtual ICollection<Historial> Historial { get; set; } = new List<Historial>();
    public virtual ICollection<FormularioCriterio> FormularioCriterio { get; set; } = new List<FormularioCriterio>();
}
