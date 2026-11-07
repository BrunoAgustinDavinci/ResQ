using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ResQ.Application.Interfaces;
using ResQ.Domain.Common;
using ResQ.Web.Models;

namespace ResQ.Web.Controllers;

/// <summary>
/// Bandeja de situaciones: supervision y administracion revisan de a un caso
/// lo que llego por la pagina publica o por la importacion del Excel. Un
/// operador no decide que casos entran.
/// </summary>
[Authorize(Roles = RolesSistema.Administrador + "," + RolesSistema.Supervisor)]
public class CasosExternosController : Controller
{
    private readonly IFormularioExternoService _service;
    private readonly ICatalogoService _catalogo;

    public CasosExternosController(IFormularioExternoService service, ICatalogoService catalogo)
    {
        _service = service;
        _catalogo = catalogo;
    }

    private int UsuarioActualId =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

    /// <summary>
    /// n es el lugar en la fila (empieza en 1). prioridadId y responsableId son
    /// lo que se eligio en el caso anterior: cada caso arranca con eso.
    /// </summary>
    public async Task<IActionResult> Index(int n = 1, int? prioridadId = null, int? responsableId = null)
    {
        var pendientes = await _service.GetPendientesAsync();
        var vm = new RevisionCasoViewModel
        {
            Total = pendientes.Count,
            PrioridadId = prioridadId,
            ResponsableId = responsableId ?? UsuarioActualId
        };

        if (pendientes.Count == 0) return View(vm);

        vm.Posicion = Math.Clamp(n, 1, pendientes.Count);
        vm.Caso = pendientes[vm.Posicion - 1];

        vm.Grupos = (await _catalogo.GetGruposConCriteriosAsync())
            .Select(g => new GrupoViewModel
            {
                Id = g.Id,
                Nombre = g.Nombre,
                Criterios = g.Criterios.Select(c => new CriterioViewModel { Id = c.Id, Descripcion = c.Nombre }).ToList()
            })
            .ToList();
        vm.Prioridades = (await _catalogo.GetPrioridadesAsync())
            .Select(p => new PrioridadViewModel { Id = p.Id, Nombre = p.Nombre })
            .ToList();
        vm.Responsables = await _catalogo.GetUsuariosAsync();

        return View(vm);
    }

    /// <summary>
    /// Despues de aceptar, el caso siguiente pasa al mismo lugar de la fila, asi
    /// que se vuelve a n con las mismas elecciones ("aceptar y siguiente").
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Aceptar(int id, int prioridadId, int responsableId, int n = 1)
    {
        var resultado = await _service.AceptarAsync(id, UsuarioActualId, prioridadId, responsableId);

        if (resultado.Exito)
            TempData["SuccessMessage"] = $"Caso aceptado: se creó la situación #SIT-{resultado.IdFormulario:D3}.";
        else
            TempData["ErrorMessage"] = resultado.Motivo;

        return VolverALaFila(n, prioridadId, responsableId);
    }

    /// <summary>"Devolver": el motivo le llega por mail a quien envio el pedido.</summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Rechazar(int id, string? motivo, int prioridadId = 0, int responsableId = -1, int n = 1)
    {
        var resultado = await _service.RechazarAsync(id, UsuarioActualId, motivo ?? string.Empty);

        if (resultado.Exito)
            TempData["SuccessMessage"] = "Caso devuelto. Aviso enviado por email a quien lo envió.";
        else
            TempData["ErrorMessage"] = resultado.Motivo;

        return VolverALaFila(n, prioridadId, responsableId);
    }

    private IActionResult VolverALaFila(int n, int prioridadId, int responsableId) =>
        RedirectToAction(nameof(Index), new
        {
            n,
            prioridadId = prioridadId > 0 ? prioridadId : (int?)null,
            responsableId = responsableId >= 0 ? responsableId : (int?)null
        });
}
