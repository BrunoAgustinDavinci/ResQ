using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ResQ.Application.Interfaces;
using ResQ.Web.Models;
using System.Security.Claims;

namespace ResQ.Web.Controllers;

/// <summary>
/// CAL-01: agenda de turnos de los casos que tiene a cargo quien está logueado.
/// Es solo lectura: los turnos se cargan desde el detalle del caso, para que
/// queden en su historial.
/// </summary>
[Authorize]
public class AgendaController : Controller
{
    private readonly ITurnoService _turnoService;

    public AgendaController(ITurnoService turnoService)
    {
        _turnoService = turnoService;
    }

    private int UsuarioActualId =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

    public async Task<IActionResult> Index(int? anio = null, int? mes = null)
    {
        var hoy = DateTime.Today;
        var primerDia = new DateTime(anio ?? hoy.Year, mes ?? hoy.Month, 1);

        return View(new AgendaViewModel
        {
            Mes = primerDia,
            Turnos = await _turnoService.GetAgendaAsync(UsuarioActualId, primerDia, primerDia.AddMonths(1)),
            Proximos = await _turnoService.GetAgendaAsync(UsuarioActualId, DateTime.Now, DateTime.Now.AddDays(30))
        });
    }
}
