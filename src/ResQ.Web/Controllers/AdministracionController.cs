using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ResQ.Application.DTOs;
using ResQ.Application.Interfaces;
using ResQ.Domain.Common;
using ResQ.Web.Models;

namespace ResQ.Web.Controllers;

/// <summary>
/// ABM-01: una sola pantalla con todos los maestros del sistema, solo para
/// administradores. Usuarias y entidades siguen usando sus propias pantallas
/// de alta y edicion (UsuarioController / ConfiguracionesController): aca se
/// listan y se linkea a esas, para no tener dos formularios que validen
/// distinto sobre la misma tabla.
/// </summary>
[Authorize(Roles = RolesSistema.Administrador)]
public class AdministracionController : Controller
{
    private readonly IAdministracionService _administracionService;
    private readonly IUsuarioService _usuarioService;
    private readonly IEntidadService _entidadService;

    public AdministracionController(
        IAdministracionService administracionService,
        IUsuarioService usuarioService,
        IEntidadService entidadService)
    {
        _administracionService = administracionService;
        _usuarioService = usuarioService;
        _entidadService = entidadService;
    }

    public async Task<IActionResult> Index(string tab = "usuarias")
    {
        var (entidades, _) = await _entidadService.GetPaginadoAsync(1, int.MaxValue);

        return View(new AdministracionViewModel
        {
            Tab = tab,
            Usuarias = (await _usuarioService.GetAllAsync()).OrderBy(u => u.Apellido).ThenBy(u => u.Nombre).ToList(),
            Roles = await _usuarioService.GetRolesAsync(),
            Entidades = entidades,
            Estados = await _administracionService.GetEstadosAsync(),
            Prioridades = await _administracionService.GetPrioridadesAsync(),
            Grupos = await _administracionService.GetGruposAsync(),
            Criterios = await _administracionService.GetCriteriosAsync(),
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> GuardarEntidad(EntidadFormViewModel model)
    {
        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = ModelState.Values.SelectMany(v => v.Errors).First().ErrorMessage;
            return RedirectToAction(nameof(Index), new { tab = "entidades" });
        }

        var dto = new EntidadDto
        {
            Id = model.Id, Nombre = model.Nombre.Trim(), Direccion = model.Direccion?.Trim(), Telefono = model.Telefono?.Trim(),
            Mail = model.Mail?.Trim(), SitioWeb = model.SitioWeb?.Trim()
        };
        if (model.Id == 0) await _entidadService.CreateAsync(dto);
        else if (!await _entidadService.UpdateAsync(dto))
        {
            TempData["ErrorMessage"] = "La entidad no existe.";
            return RedirectToAction(nameof(Index), new { tab = "entidades" });
        }

        TempData["SuccessMessage"] = "Entidad guardada.";
        return RedirectToAction(nameof(Index), new { tab = "entidades" });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> GuardarEstado(EstadoMaestroDto dto) =>
        Responder(_administracionService.GuardarEstadoAsync(dto), "estados", "Estado guardado.");

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> EliminarEstado(int id) =>
        Responder(_administracionService.EliminarEstadoAsync(id), "estados", "Estado eliminado.");

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> GuardarPrioridad(PrioridadMaestroDto dto) =>
        Responder(_administracionService.GuardarPrioridadAsync(dto), "prioridades", "Prioridad guardada.");

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> EliminarPrioridad(int id) =>
        Responder(_administracionService.EliminarPrioridadAsync(id), "prioridades", "Prioridad eliminada.");

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> GuardarGrupo(GrupoMaestroDto dto) =>
        Responder(_administracionService.GuardarGrupoAsync(dto), "grupos", "Grupo guardado.");

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> EliminarGrupo(int id) =>
        Responder(_administracionService.EliminarGrupoAsync(id), "grupos", "Grupo eliminado.");

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> GuardarCriterio(CriterioMaestroDto dto) =>
        Responder(_administracionService.GuardarCriterioAsync(dto), "criterios", "Criterio guardado.");

    [HttpPost]
    [ValidateAntiForgeryToken]
    public Task<IActionResult> EliminarCriterio(int id) =>
        Responder(_administracionService.EliminarCriterioAsync(id), "criterios", "Criterio eliminado.");

    /// <summary>Mismo cierre para todas las acciones: mensaje y vuelta a su solapa.</summary>
    private async Task<IActionResult> Responder(Task<ResultadoOperacionDto> operacion, string tab, string mensajeOk)
    {
        var resultado = await operacion;
        if (resultado.Exito) TempData["SuccessMessage"] = mensajeOk;
        else TempData["ErrorMessage"] = resultado.Motivo;

        return RedirectToAction(nameof(Index), new { tab });
    }
}
