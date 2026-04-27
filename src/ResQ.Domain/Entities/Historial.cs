using ResQ.Domain.Common;

namespace ResQ.Domain.Entities;

public class Historial : BaseEntity
{
    public int IdFormulario { get; set; }
    public int IdUsuario { get; set; }
    public DateTime FechaCambio { get; set; }
    public string? Comentario { get; set; }

    // Navegación
    public virtual Formulario? Formulario { get; set; }
    public virtual Usuario? Usuario { get; set; }
    public virtual ICollection<HistorialDetalle> HistorialDetalles { get; set; } = new List<HistorialDetalle>();
}
