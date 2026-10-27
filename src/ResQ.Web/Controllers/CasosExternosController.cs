using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ResQ.Application.Interfaces;
using ResQ.Domain.Common;

namespace ResQ.Web.Controllers;

/// <summary>
/// FORM-EXT: bandeja donde supervision y administracion revisan los casos
/// mandados desde la pagina publica. Un operador no decide que casos entran.
/// </summary>
[Authorize(Roles = RolesSistema.Administrador + "," + RolesSistema.Supervisor)]
public class CasosExternosController : Controller
{
    private readonly IFormularioExternoService _service;

    public CasosExternosController(IFormularioExternoService service)
    {
        _service = service;
    }

    private int UsuarioActualId =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

    public async Task<IActionResult> Index() => View(await _service.GetPendientesAsync());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Aceptar(int id)
    {
        var resultado = await _service.AceptarAsync(id, UsuarioActualId);

        if (resultado.Exito)
            TempData["SuccessMessage"] = $"Caso aceptado: se creó la situación #SIT-{resultado.IdFormulario:D3}. Ajustá la prioridad desde el detalle.";
        else
            TempData["ErrorMessage"] = resultado.Motivo;

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Rechazar(int id, string? motivo)
    {
        var resultado = await _service.RechazarAsync(id, UsuarioActualId, motivo ?? string.Empty);

        if (resultado.Exito)
            TempData["SuccessMessage"] = "Caso rechazado. Se le avisó por email a quien lo envió.";
        else
            TempData["ErrorMessage"] = resultado.Motivo;

        return RedirectToAction(nameof(Index));
    }
}
