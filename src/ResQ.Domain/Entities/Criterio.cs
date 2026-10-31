using ResQ.Domain.Common;

namespace ResQ.Domain.Entities;

public class Criterio : BaseEntity
{
    public int IdGrupo { get; set; }
    public string Descripcion { get; set; } = string.Empty;

    /// <summary>"SIN PROBLEMAS DE ...": dice que en ese grupo no hay nada que atender.</summary>
    public bool EsSinProblemas => Descripcion.StartsWith("SIN PROBLEMAS", StringComparison.OrdinalIgnoreCase);

    // Navegación
    public virtual Grupo? Grupo { get; set; }
    public virtual ICollection<FormularioCriterio> FormularioCriterio { get; set; } = new List<FormularioCriterio>();
}
