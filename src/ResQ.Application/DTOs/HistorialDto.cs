namespace ResQ.Application.DTOs;

public class HistorialDto
{
    public int Id { get; set; }
    public DateTime FechaCambio { get; set; }
    public string? Comentario { get; set; }

    /// <summary>Quién hizo el cambio. "Sistema" si el usuario ya no existe.</summary>
    public string Autor { get; set; } = "Sistema";

    public List<HistorialDetalleDto> Detalles { get; set; } = new();
}

public class HistorialDetalleDto
{
    public string CampoModificado { get; set; } = string.Empty;
    public string? ValorAnterior { get; set; }
    public string? ValorNuevo { get; set; }
}
