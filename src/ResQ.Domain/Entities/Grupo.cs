using ResQ.Domain.Common;

namespace ResQ.Domain.Entities;

public class Grupo : BaseEntity
{
    public string Nombre { get; set; } = string.Empty;

    // Navegación
    public virtual ICollection<Criterio> Criterios { get; set; } = new List<Criterio>();
}
