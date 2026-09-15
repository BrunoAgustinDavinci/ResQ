using ResQ.Domain.Common;

namespace ResQ.Domain.Entities;

public class Prioridad : BaseEntity
{
    public string Nombre { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;

    /// <summary>De la más urgente a la menos urgente.</summary>
    public int Orden { get; set; }

    /// <summary>Variante de Bootstrap para badges y barras (ej. "danger", "warning").</summary>
    public string ColorBootstrap { get; set; } = "secondary";

    /// <summary>Si los casos con esta prioridad cuentan como críticos en los reportes.</summary>
    public bool EsCritica { get; set; }

    // Navegación
    public virtual ICollection<Formulario> Formularios { get; set; } = new List<Formulario>();
}
