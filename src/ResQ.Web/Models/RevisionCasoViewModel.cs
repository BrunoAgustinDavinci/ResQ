using ResQ.Application.DTOs;

namespace ResQ.Web.Models;

/// <summary>
/// Bandeja de situaciones: un pedido pendiente (de la pagina publica o de la
/// importacion) mostrado de a uno, en solo lectura, para aceptarlo o devolverlo.
/// </summary>
public class RevisionCasoViewModel
{
    /// <summary>El pedido que se esta revisando; null si no hay ninguno pendiente.</summary>
    public FormularioExternoDto? Caso { get; set; }

    /// <summary>Lugar en la fila (empieza en 1) y cuantos pendientes hay.</summary>
    public int Posicion { get; set; }
    public int Total { get; set; }

    public List<GrupoViewModel> Grupos { get; set; } = new();
    public List<PrioridadViewModel> Prioridades { get; set; } = new();
    public List<OpcionDto> Responsables { get; set; } = new();

    /// <summary>Eleccion del caso anterior, para no repetirla en cada uno. Null la primera vez.</summary>
    public int? PrioridadId { get; set; }
    public int ResponsableId { get; set; }
}
