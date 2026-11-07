using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ResQ.Application.DTOs;
using ResQ.Application.Interfaces;
using ResQ.Domain.Common;
using ResQ.Web.Models;

namespace ResQ.Web.Controllers;

[Authorize(Roles = RolesSistema.Administrador)]
public class ConfiguracionesController : Controller
{
    private readonly IEntidadService _entidadService;

    public ConfiguracionesController(IEntidadService entidadService)
    {
        _entidadService = entidadService;
    }

    /// <summary>
    /// El listado vive en la solapa Entidades del ABM. Esta ruta queda por si
    /// alguien la tiene guardada, y es adonde vuelven Cancelar y los guardados.
    /// </summary>
    public IActionResult Index() => VolverAlAbm();

    private IActionResult VolverAlAbm() =>
        RedirectToAction("Index", "Administracion", new { tab = "entidades" });

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var (exito, motivo) = await _entidadService.DeleteAsync(id);

        if (exito) TempData["SuccessMessage"] = "Entidad eliminada";
        else TempData["ErrorMessage"] = motivo;

        return VolverAlAbm();
    }
}
