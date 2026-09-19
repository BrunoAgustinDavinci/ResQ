using ResQ.Domain.Common;

namespace ResQ.Domain.Entities;

/// <summary>
/// Comentario publicado sobre un caso, como en un foro: se agregan de a uno,
/// quedan firmados por su autor y solo el autor puede editarlos.
/// </summary>
public class Comentario : BaseEntity
{
    public int IdFormulario { get; set; }
    public int IdUsuario { get; set; }

    /// <summary>Encriptado con AES (puede contener datos sensibles del menor).</summary>
    public string Texto { get; set; } = string.Empty;

    public DateTime FechaCreacion { get; set; }
    public DateTime? FechaEdicion { get; set; }

    // Navegación
    public virtual Formulario? Formulario { get; set; }
    public virtual Usuario? Usuario { get; set; }
}
