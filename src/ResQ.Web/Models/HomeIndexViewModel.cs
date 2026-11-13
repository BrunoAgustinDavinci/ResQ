namespace ResQ.Web.Models;

public class HomeIndexViewModel
{
    // Filtros
    public string? SearchTerm { get; set; }
    public int? EstadoId { get; set; }
    public int? PrioridadId { get; set; }
    public int? ResponsableId { get; set; }

    /// <summary>FIL-01: grupo de evaluacion (Salud, Educacion, ...).</summary>
    public int? GrupoId { get; set; }

    // Columnas Kanban (dinámicas desde BD)
    public List<KanbanColumnaViewModel> Columnas { get; set; } = new();

    /// <summary>MAPA-01: mismas situaciones ya filtradas, en una lista plana para el mapa.</summary>
    public List<SituacionCardViewModel> Situaciones { get; set; } = new();

    // Datos para filtros
    public List<EstadoViewModel> Estados { get; set; } = new();
    public List<PrioridadViewModel> Prioridades { get; set; } = new();
    public List<UsuarioViewModel> Usuarios { get; set; } = new();
    public List<GrupoViewModel> Grupos { get; set; } = new();
}

public class KanbanColumnaViewModel
{
    public int EstadoId { get; set; }
    public string Titulo { get; set; } = string.Empty;
    public string Color { get; set; } = "#8A8178";
    public string Badge { get; set; } = "secondary";
    public bool EsEstadoFinal { get; set; } = false;
    public List<SituacionCardViewModel> Situaciones { get; set; } = new();
}

public class SituacionCardViewModel
{
    public int Id { get; set; }
    public string IdFormateado => Id.ToString("D3"); // 001, 002, etc
    public Guid Codigo { get; set; }
    public double? Latitud { get; set; }
    public double? Longitud { get; set; }
    public string NombreMenor { get; set; } = string.Empty;
    public DateTime FechaCarga { get; set; }
    public DateTime UltimaModificacion { get; set; }
    public List<int> GruposIds { get; set; } = new();
    public string? NombreResponsable { get; set; }
    public string NombrePrioridad { get; set; } = string.Empty;
    public string ClasePrioridad { get; set; } = string.Empty;
    public string TipoGrupo { get; set; } = string.Empty;
    public int? Edad { get; set; }
    public string? NombreEntidad { get; set; }
    public int? IdResponsable { get; set; }
    public bool EsCritica { get; set; }
}

public class EstadoViewModel
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
}

public class PrioridadViewModel
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
}

public class UsuarioViewModel
{
    public int Id { get; set; }
    public string NombreCompleto { get; set; } = string.Empty;
}
