using ResQ.Domain.Common;

namespace ResQ.Domain.Entities;

public class Prioridad : BaseEntity
{
    public string Nombre { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;

    // Navegación
    public virtual ICollection<Formulario> Formularios { get; set; } = new List<Formulario>();
}
