namespace ResQ.Application.DTOs;

/// <summary>FORM-EXT: caso mandado desde la pagina publica, ya descifrado.</summary>
public class FormularioExternoDto
{
    public int Id { get; set; }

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
    public string? NombreEntidad { get; set; }

    /// <summary>Cuando se completo el pedido. Si viene sin completar se usa el momento de la carga.</summary>
    public DateTime FechaEnvio { get; set; }

    public string Origen { get; set; } = string.Empty;

    /// <summary>Avisos de la carga que conviene revisar (entidad generica, criterio no reconocido...).</summary>
    public List<string> Avisos { get; set; } = new();

    /// <summary>Id del caso real que ya tiene este DNI, si existe.</summary>
    public int? DniExistente { get; set; }

    /// <summary>Hay otro pedido pendiente con el mismo DNI.</summary>
    public bool DniRepetidoEnBandeja { get; set; }

    public string Estado { get; set; } = string.Empty;
    public string? MotivoRechazo { get; set; }

    public List<int> Criterios { get; set; } = new();

    /// <summary>Descripcion de los criterios marcados, para mostrarlos en la bandeja.</summary>
    public List<string> CriteriosTexto { get; set; } = new();
}
