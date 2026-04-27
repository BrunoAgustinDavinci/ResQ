using ResQ.Domain.Common;

namespace ResQ.Domain.Entities;

public class Rol : BaseEntity
{
    public string Nombre { get; set; } = string.Empty;

    // Navegación
    public virtual ICollection<Usuario> Usuarios { get; set; } = new List<Usuario>();
}
