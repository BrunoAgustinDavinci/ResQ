using ResQ.Domain.Common;

namespace ResQ.Domain.Entities;

public class Entidad : BaseEntity
{
    public string Nombre { get; set; } = string.Empty;
    public string? Direccion { get; set; }
    public string? Telefono { get; set; }
    public string? Mail { get; set; }
    public string? SitioWeb { get; set; }
    public bool EsGenerica { get; set; }

    // Navegación
    public virtual ICollection<Formulario> Formularios { get; set; } = new List<Formulario>();
}
