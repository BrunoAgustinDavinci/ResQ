using ResQ.Application.DTOs;

namespace ResQ.Web.Models;

public class AgendaViewModel
{
    /// <summary>Primer día del mes que se está mirando.</summary>
    public DateTime Mes { get; set; }

    public List<TurnoDto> Turnos { get; set; } = new();

    /// <summary>Turnos de los próximos 30 días, para la lista de abajo.</summary>
    public List<TurnoDto> Proximos { get; set; } = new();
}
