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

    private const int PageSize = 10;

    public async Task<IActionResult> Index(int page = 1)
    {
        if (page < 1) page = 1;

        var (entidades, total) = await _entidadService.GetPaginadoAsync(page, PageSize);

        ViewBag.PaginaActual = page;
        ViewBag.TotalPaginas = (int)Math.Ceiling(total / (double)PageSize);

        return View(entidades.Select(e => new EntidadListViewModel
        {
            Id = e.Id,
            Nombre = e.Nombre,
            Direccion = e.Direccion,
            Telefono = e.Telefono,
            Mail = e.Mail
        }).ToList());
    }

    [HttpGet]
    public IActionResult Create() => View(new EntidadFormViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(EntidadFormViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        await _entidadService.CreateAsync(AViewModelDto(model));

        TempData["SuccessMessage"] = "Entidad creada correctamente";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var entidad = await _entidadService.GetByIdAsync(id);
        if (entidad is null) return NotFound();

        return View(new EntidadFormViewModel
        {
            Id = entidad.Id,
            Nombre = entidad.Nombre,
            Direccion = entidad.Direccion,
            Telefono = entidad.Telefono,
            Mail = entidad.Mail,
            SitioWeb = entidad.SitioWeb
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(EntidadFormViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        if (!await _entidadService.UpdateAsync(AViewModelDto(model)))
            return NotFound();

        TempData["SuccessMessage"] = "Entidad actualizada correctamente";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var (exito, motivo) = await _entidadService.DeleteAsync(id);

        if (exito) TempData["SuccessMessage"] = "Entidad eliminada";
        else TempData["ErrorMessage"] = motivo;

        return RedirectToAction(nameof(Index));
    }

    private static EntidadDto AViewModelDto(EntidadFormViewModel model) => new()
    {
        Id = model.Id,
        Nombre = model.Nombre,
        Direccion = model.Direccion,
        Telefono = model.Telefono,
        Mail = model.Mail,
        SitioWeb = model.SitioWeb
    };
}
