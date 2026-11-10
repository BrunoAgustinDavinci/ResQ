using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ResQ.Application.Interfaces;
using System.Security.Claims;

namespace ResQ.Web.Controllers;

/// <summary>NOT-01: lo que consulta la campanita del navbar.</summary>
[Authorize]
public class NotificacionController : Controller
{
    private readonly INotificacionService _notificacionService;

    public NotificacionController(INotificacionService notificacionService)
    {
        _notificacionService = notificacionService;
    }

    private int UsuarioActualId =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

    public async Task<IActionResult> Resumen()
    {
        var items = await _notificacionService.GetUltimasAsync(UsuarioActualId);
        return Json(new
        {
            cantidad = await _notificacionService.ContarNoLeidasAsync(UsuarioActualId),
            items = items.Select(n => new
            {
                n.Id,
                n.Tipo,
                n.Texto,
                n.Link,
                n.Leida,
                fecha = n.Fecha.ToString("dd/MM HH:mm")
            })
        });
    }

    [HttpPost]
    public async Task<IActionResult> MarcarLeida([FromBody] int id)
    {
        await _notificacionService.MarcarLeidaAsync(id, UsuarioActualId);
        return Json(new { success = true });
    }

    [HttpPost]
    public async Task<IActionResult> MarcarTodasLeidas()
    {
        await _notificacionService.MarcarTodasLeidasAsync(UsuarioActualId);
        return Json(new { success = true });
    }
}
