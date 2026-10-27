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

    public DateTime FechaEnvio { get; set; }
    public string Estado { get; set; } = string.Empty;
    public string? MotivoRechazo { get; set; }

    public List<int> Criterios { get; set; } = new();

    /// <summary>Descripcion de los criterios marcados, para mostrarlos en la bandeja.</summary>
    public List<string> CriteriosTexto { get; set; } = new();
}
