using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ResQ.Application.Interfaces;

namespace ResQ.Web.Controllers;

/// <summary>
/// Directorio de entidades en tarjetas, para todo el equipo. El alta y la
/// edición siguen en el ABM (solo administradores): como las tarjetas salen de
/// la misma tabla, una entidad nueva aparece aquí apenas se guarda.
/// </summary>
[Authorize]
public class EntidadesController : Controller
{
    private readonly IEntidadService _entidadService;

    public EntidadesController(IEntidadService entidadService)
    {
        _entidadService = entidadService;
    }

    public async Task<IActionResult> Index()
    {
        var (entidades, _) = await _entidadService.GetPaginadoAsync(1, int.MaxValue);
        return View(entidades);
    }
}
