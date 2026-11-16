using ResQ.Application.DTOs;

namespace ResQ.Web.Models;

public class ReportesIndexViewModel
{
    public int TotalCasos { get; set; }
    public int CasosCriticos { get; set; }
    /// <summary>Una tarjeta por estado de la base, en su orden.</summary>
    public List<EstadisticaItemViewModel> TarjetasEstado { get; set; } = new();

    public List<EstadisticaItemViewModel> PorEstado { get; set; } = new();
    public List<EstadisticaItemViewModel> PorPrioridad { get; set; } = new();
    public List<EstadisticaItemViewModel> PorResponsable { get; set; } = new();
    public List<EstadisticaMesViewModel> PorMes { get; set; } = new();
    public List<GrupoEstadisticaViewModel> PorGrupo { get; set; } = new();

    public ReportesFiltroViewModel Filtro { get; set; } = new();
    public OpcionesFiltroDto Opciones { get; set; } = new();
}

/// <summary>
/// Filtros del reporte tal como llegan por querystring. Se mapea a
/// ReporteFiltroDto para pasarlo a la capa Application.
/// </summary>
public class ReportesFiltroViewModel
{
    // Varias opciones por filtro: llegan repetidas en la URL (?EstadoIds=1&EstadoIds=2).
    public List<int> GrupoIds { get; set; } = new();
    public List<int> CriterioIds { get; set; } = new();
    public List<int> EntidadIds { get; set; } = new();
    public List<int> ResponsableIds { get; set; } = new();
    public List<int> EstadoIds { get; set; } = new();
    public List<int> PrioridadIds { get; set; } = new();
    public List<string> CodigosPostales { get; set; } = new();
    public int? EdadMin { get; set; }
    public int? EdadMax { get; set; }
    public DateTime? FechaDesde { get; set; }
    public DateTime? FechaHasta { get; set; }

    public ReporteFiltroDto ToDto() => new()
    {
        GrupoIds = GrupoIds,
        CriterioIds = CriterioIds,
        EntidadIds = EntidadIds,
        ResponsableIds = ResponsableIds,
        EstadoIds = EstadoIds,
        PrioridadIds = PrioridadIds,
        CodigosPostales = CodigosPostales.Where(c => !string.IsNullOrWhiteSpace(c)).ToList(),
        EdadMin = EdadMin,
        EdadMax = EdadMax,
        FechaDesde = FechaDesde,
        FechaHasta = FechaHasta
    };

    /// <summary>Cantidad de filtros distintos activos (cada lista cuenta una vez, tenga las opciones que tenga).</summary>
    public int CantidadActivos =>
        (GrupoIds.Count > 0 ? 1 : 0) +
        (CriterioIds.Count > 0 ? 1 : 0) +
        (EntidadIds.Count > 0 ? 1 : 0) +
        (ResponsableIds.Count > 0 ? 1 : 0) +
        (EstadoIds.Count > 0 ? 1 : 0) +
        (PrioridadIds.Count > 0 ? 1 : 0) +
        (CodigosPostales.Any(c => !string.IsNullOrWhiteSpace(c)) ? 1 : 0) +
        (EdadMin.HasValue ? 1 : 0) +
        (EdadMax.HasValue ? 1 : 0) +
        (FechaDesde.HasValue ? 1 : 0) +
        (FechaHasta.HasValue ? 1 : 0);
}

public class GrupoEstadisticaViewModel
{
    public string Nombre { get; set; } = string.Empty;
    public int Casos { get; set; }
    public List<EstadisticaItemViewModel> Criterios { get; set; } = new();
}

/// <summary>Desplegable de casillas de los filtros del reporte (ver Views/Reportes/_FiltroMultiple).</summary>
public class FiltroMultipleViewModel
{
    public string Nombre { get; set; } = string.Empty;       // name de los checkboxes (= propiedad del filtro)
    public string Etiqueta { get; set; } = string.Empty;
    public string TextoTodos { get; set; } = "Todos";
    public List<(string Valor, string Texto, int? Grupo)> Opciones { get; set; } = new();
    public HashSet<string> Elegidos { get; set; } = new();
}

public class EstadisticaItemViewModel
{
    public string Nombre { get; set; } = string.Empty;
    public int Cantidad { get; set; }
    public double Porcentaje { get; set; }
    public string Color { get; set; } = "primary";
}

public class EstadisticaMesViewModel
{
    public string Mes { get; set; } = string.Empty;
    public int Cantidad { get; set; }
}
