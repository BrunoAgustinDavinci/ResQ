namespace ResQ.Domain.Entities;

public class FormularioCriterio
{
    public int IdFormulario { get; set; }
    public int IdCriterio { get; set; }

    // Navegación
    public virtual Formulario? Formulario { get; set; }
    public virtual Criterio? Criterio { get; set; }
}
