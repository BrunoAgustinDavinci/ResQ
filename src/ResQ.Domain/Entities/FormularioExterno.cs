using ResQ.Domain.Common;

namespace ResQ.Domain.Entities;

/// <summary>
/// FORM-EXT: caso mandado por un tercero desde la pagina publica. Es una tabla
/// de staging separada de Formulario: lo publico nunca escribe en los casos
/// reales, asi que un envio basura o malicioso como mucho deja una fila que un
/// supervisor rechaza. Al aceptarse se crea el Formulario real.
///
/// Mismos campos que el alta interna salvo la prioridad, que la define quien
/// revisa. Los campos sensibles se guardan cifrados como en Formulario.
/// </summary>
public class FormularioExterno : BaseEntity
{
    public const string EstadoPendiente = "Pendiente";
    public const string EstadoAceptado = "Aceptado";
    public const string EstadoRechazado = "Rechazado";

    public const string OrigenFormularioExterno = "Formulario externo";
    public const string OrigenImportacion = "Importación";

    public string NombreSolicitante { get; set; } = string.Empty;
    public string MailSolicitante { get; set; } = string.Empty;
    public string TelefonoSolicitante { get; set; } = string.Empty;

    public string? NombreMenor { get; set; }
    public string? DNI { get; set; }
    public DateTime? FechaNacimiento { get; set; }
    public int? Edad { get; set; }

    public string? Calle { get; set; }
    public string Altura { get; set; } = string.Empty;
    public string CodigoPostal { get; set; } = string.Empty;

    public string? MesaArticulacion { get; set; }
    public string? Comentarios { get; set; }

    public int EntidadId { get; set; }

    /// <summary>De donde vino el pedido: la pagina publica o la importacion del Excel del Google Form.</summary>
    public string Origen { get; set; } = OrigenFormularioExterno;

    /// <summary>Avisos que dejo la carga (entidad generica, criterio no reconocido...), uno por linea, cifrados.</summary>
    public string? Avisos { get; set; }

    public string Estado { get; set; } = EstadoPendiente;
    public string? MotivoRechazo { get; set; }
    public DateTime FechaEnvio { get; set; }

    public DateTime? FechaRevision { get; set; }
    public int? IdUsuarioRevisor { get; set; }

    /// <summary>El caso real que se creo al aceptar. Null mientras no se acepte.</summary>
    public int? IdFormularioCreado { get; set; }

    // Navegación
    public virtual Entidad? Entidad { get; set; }
    public virtual Usuario? UsuarioRevisor { get; set; }
    public virtual Formulario? FormularioCreado { get; set; }
    public virtual ICollection<FormularioExternoCriterio> Criterios { get; set; } = new List<FormularioExternoCriterio>();
}

public class FormularioExternoCriterio
{
    public int IdFormularioExterno { get; set; }
    public int IdCriterio { get; set; }

    public virtual FormularioExterno? FormularioExterno { get; set; }
    public virtual Criterio? Criterio { get; set; }
}
