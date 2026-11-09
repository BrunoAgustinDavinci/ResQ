namespace ResQ.Application.DTOs;

public class FormularioDto
{
    public int Id { get; set; }
    public Guid Codigo { get; set; }
    public double? Latitud { get; set; }
    public double? Longitud { get; set; }
    public string? Localidad { get; set; }
    public string? IdDepartamentoGeoref { get; set; }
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
    public DateTime FechaCarga { get; set; }

    /// <summary>Último movimiento del caso (último registro del historial; si no hay, la carga).</summary>
    public DateTime UltimaModificacion { get; set; }
    
    // Relaciones
    public int EntidadId { get; set; }
    public string? NombreEntidad { get; set; }
    public int IdEstado { get; set; }
    public string? NombreEstado { get; set; }
    public int? IdUsuarioResponsable { get; set; }
    public string? NombreResponsable { get; set; }
    public int IdPrioridad { get; set; }
    public string? NombrePrioridad { get; set; }
    
    // Grupo principal del caso (primer grupo con criterio marcado)
    public string TipoGrupo { get; set; } = "Sin grupo";

    /// <summary>Ids de los grupos de evaluacion con algun criterio marcado que no sea "SIN PROBLEMAS" (para filtrar).</summary>
    public List<int> GruposConProblemas { get; set; } = new();

    // Criterios seleccionados agrupados por nombre de grupo
    public Dictionary<string, List<string>> CriteriosPorGrupo { get; set; } = new();

    // Dirección completa para Google Maps
    public string DireccionCompleta =>
        !string.IsNullOrEmpty(Calle) ? $"{Calle} {Altura}, {CodigoPostal}" : string.Empty;
}
