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

    public ReportesFiltroViewModel Filtro { get; set; } = new();
    public OpcionesFiltroDto Opciones { get; set; } = new();
}

/// <summary>
/// Filtros del reporte tal como llegan por querystring. Se mapea a
/// ReporteFiltroDto para pasarlo a la capa Application.
/// </summary>
public class ReportesFiltroViewModel
{
    public int? CriterioId { get; set; }
    public int? EntidadId { get; set; }
    public int? ResponsableId { get; set; }
    public int? EstadoId { get; set; }
    public int? PrioridadId { get; set; }
    public int? EdadMin { get; set; }
    public int? EdadMax { get; set; }
    public DateTime? FechaDesde { get; set; }
    public DateTime? FechaHasta { get; set; }
    public string? CodigoPostal { get; set; }

    public ReporteFiltroDto ToDto() => new()
    {
        CriterioId = CriterioId,
        EntidadId = EntidadId,
        ResponsableId = ResponsableId,
        EstadoId = EstadoId,
        PrioridadId = PrioridadId,
        EdadMin = EdadMin,
        EdadMax = EdadMax,
        FechaDesde = FechaDesde,
        FechaHasta = FechaHasta,
        CodigoPostal = CodigoPostal
    };

    public int CantidadActivos =>
        (CriterioId.HasValue ? 1 : 0) +
        (EntidadId.HasValue ? 1 : 0) +
        (ResponsableId.HasValue ? 1 : 0) +
        (EstadoId.HasValue ? 1 : 0) +
        (PrioridadId.HasValue ? 1 : 0) +
        (EdadMin.HasValue ? 1 : 0) +
        (EdadMax.HasValue ? 1 : 0) +
        (FechaDesde.HasValue ? 1 : 0) +
        (FechaHasta.HasValue ? 1 : 0) +
        (string.IsNullOrWhiteSpace(CodigoPostal) ? 0 : 1);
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
