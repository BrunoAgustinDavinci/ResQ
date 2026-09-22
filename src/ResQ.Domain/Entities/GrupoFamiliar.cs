using ResQ.Domain.Common;

namespace ResQ.Domain.Entities;

/// <summary>
/// Agrupa casos que son familiares entre si (hermanos, mismo hogar). Un caso
/// pertenece a lo sumo a un grupo; el grupo desaparece cuando le queda un solo
/// integrante, para no dejar grupos de una sola persona dando vueltas.
/// </summary>
public class GrupoFamiliar : BaseEntity
{
    public virtual ICollection<Formulario> Formularios { get; set; } = new List<Formulario>();
}
