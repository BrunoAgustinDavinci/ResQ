using ResQ.Domain.Common;

namespace ResQ.Domain.Entities;

public class Adjunto : BaseEntity
{
    public int IdFormulario { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Ruta { get; set; } = string.Empty;

    // Navegación
    public virtual Formulario? Formulario { get; set; }
}
