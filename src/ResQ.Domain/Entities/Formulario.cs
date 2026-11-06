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

    // Información adicional
    public string? MesaArticulacion { get; set; }
    public string? Comentarios { get; set; }
    public DateTime FechaCarga { get; set; }

    /// <summary>SEC-02: identificador no adivinable para la URL del detalle,
    /// en vez del Id secuencial de la base.</summary>
    public Guid Codigo { get; set; } = Guid.NewGuid();

    // MAPA-01: geocodificadas al guardar el caso (ver GeocodificacionService).
    // Null si la direccion no geocodifico. Van CIFRADAS (como Calle y Altura): en
    // claro, quien tuviera acceso a la base veria donde vive cada caso. El servicio
    // las pasa a numero al leer.
    public string? Latitud { get; set; }
    public string? Longitud { get; set; }

    // DIR-01: la zona elegida en el buscador de direcciones. Sin esto, "Marmol 4072" no
    // dice si es el de San Miguel o el de La Matanza.
    /// <summary>"Bella Vista, San Miguel". Null si la calle no se eligio de la lista. Cifrada.</summary>
    public string? Localidad { get; set; }

    /// <summary>Codigo de partido (departamento) de Georef, para volver a ubicar el numero. Cifrado.</summary>
    public string? IdDepartamentoGeoref { get; set; }

    // Foreign Keys
    public int EntidadId { get; set; }
    public int IdEstado { get; set; }
    /// <summary>Null = caso sin asignar.</summary>
    public int? IdUsuarioResponsable { get; set; }
    public int IdPrioridad { get; set; }

    /// <summary>FAM-01: caso familiar (hermanos, mismo hogar). Null si no tiene.</summary>
    public int? IdGrupoFamiliar { get; set; }

    // Navegación
    public virtual Entidad? Entidad { get; set; }
    public virtual Estado? Estado { get; set; }
    public virtual Usuario? UsuarioResponsable { get; set; }
    public virtual Prioridad? Prioridad { get; set; }
    public virtual GrupoFamiliar? GrupoFamiliar { get; set; }
    public virtual ICollection<Adjunto> Adjunto { get; set; } = new List<Adjunto>();
    public virtual ICollection<Historial> Historial { get; set; } = new List<Historial>();
    public virtual ICollection<FormularioCriterio> FormularioCriterio { get; set; } = new List<FormularioCriterio>();
}
