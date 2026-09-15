namespace ResQ.Application.DTOs;

/// <summary>
/// Criterios de filtrado del reporte. Todos opcionales: un campo en null
/// significa "no filtrar por esto".
/// </summary>
public class ReporteFiltroDto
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

    /// <summary>
    /// Zona, representada por el codigo postal. Se filtra en memoria y no por
    /// SQL: la columna esta encriptada (ver CRIT-02 en el plan de seguimiento).
    /// </summary>
    public string? CodigoPostal { get; set; }

    public bool TieneAlgunFiltro =>
        CriterioId.HasValue || EntidadId.HasValue || ResponsableId.HasValue ||
        EstadoId.HasValue || PrioridadId.HasValue || EdadMin.HasValue ||
        EdadMax.HasValue || FechaDesde.HasValue || FechaHasta.HasValue ||
        !string.IsNullOrWhiteSpace(CodigoPostal);
}

/// <summary>Resultado agregado del reporte. Sin datos de presentacion (colores, formato).</summary>
public class ReporteResultadoDto
{
    public int TotalCasos { get; set; }
    public int CasosCriticos { get; set; }
    /// <summary>
    /// Cantidad de casos en cada estado, tal como están definidos en la tabla
    /// Estado: todos, en su Orden y con su color, incluidos los que tengan cero.
    /// Coincide con las columnas del tablero, en lugar de agrupar estados en
    /// categorías propias del reporte.
    /// </summary>
    public List<ConteoDto> CasosPorEstado { get; set; } = new();

    public List<ConteoDto> PorEstado { get; set; } = new();
    public List<ConteoDto> PorPrioridad { get; set; } = new();
    public List<ConteoDto> PorResponsable { get; set; } = new();
    public List<ConteoMesDto> PorMes { get; set; } = new();
}

public class ConteoDto
{
    public string Nombre { get; set; } = string.Empty;
    public int Cantidad { get; set; }

    /// <summary>Variante de Bootstrap tomada de la base; null si la agrupación no tiene color propio.</summary>
    public string? Color { get; set; }
}

public class ConteoMesDto
{
    public int Anio { get; set; }
    public int Mes { get; set; }
    public int Cantidad { get; set; }
}

/// <summary>Valores disponibles para poblar los desplegables de filtro.</summary>
public class OpcionesFiltroDto
{
    public List<OpcionDto> Criterios { get; set; } = new();
    public List<OpcionDto> Entidades { get; set; } = new();
    public List<OpcionDto> Responsables { get; set; } = new();
    public List<OpcionDto> Estados { get; set; } = new();
    public List<OpcionDto> Prioridades { get; set; } = new();

    /// <summary>Codigos postales presentes en los datos, ya desencriptados y ordenados.</summary>
    public List<string> Zonas { get; set; } = new();
}

public class OpcionDto
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
}

/// <summary>
/// Un filtro activo, ya resuelto a texto legible (por ejemplo "Zona" / "1704"),
/// para dejar constancia en el archivo exportado de sobre que recorte de datos
/// se generaron los numeros.
/// </summary>
public class FiltroAplicadoDto
{
    public string Campo { get; set; } = string.Empty;
    public string Valor { get; set; } = string.Empty;
}
