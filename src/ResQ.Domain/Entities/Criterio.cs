using ResQ.Domain.Common;

namespace ResQ.Domain.Entities;

public class Criterio : BaseEntity
{
    public int IdGrupo { get; set; }
    public string Descripcion { get; set; } = string.Empty;

    // Navegación
    public virtual Grupo? Grupo { get; set; }
    public virtual ICollection<FormularioCriterio> FormularioCriterio { get; set; } = new List<FormularioCriterio>();
}
