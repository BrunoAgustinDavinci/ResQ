using ResQ.Domain.Common;

namespace ResQ.Domain.Entities;

public class HistorialDetalle : BaseEntity
{
    public int IdHistorial { get; set; }
    public string CampoModificado { get; set; } = string.Empty;
    public string? ValorAnterior { get; set; }
    public string? ValorNuevo { get; set; }

    // Navegación
    public virtual Historial? Historial { get; set; }
}
