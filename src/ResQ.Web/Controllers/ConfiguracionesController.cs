using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ResQ.Domain.Common;
using ResQ.Domain.Entities;
using ResQ.Infrastructure.Data;
using ResQ.Web.Models;

namespace ResQ.Web.Controllers;

[Authorize(Roles = RolesSistema.Administrador)]
public class ConfiguracionesController : Controller
{
    private readonly ResQDbContext _context;

    public ConfiguracionesController(ResQDbContext context)
    {
        _context = context;
    }

    private const int PageSize = 10;

    public async Task<IActionResult> Index(int page = 1)
    {
        var query = _context.Entidad.Where(e => !e.EsGenerica);
        var total = await query.CountAsync();

        var entidades = await query
            .OrderBy(e => e.Nombre)
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
            .Select(e => new EntidadListViewModel
            {
                Id = e.Id,
                Nombre = e.Nombre,
                Direccion = e.Direccion,
                Telefono = e.Telefono,
                Mail = e.Mail
            })
            .ToListAsync();

        ViewBag.PaginaActual = page;
        ViewBag.TotalPaginas = (int)Math.Ceiling(total / (double)PageSize);

        return View(entidades);
    }

    [HttpGet]
    public IActionResult Create() => View(new EntidadFormViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(EntidadFormViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var entidad = new Entidad
        {
            Nombre = model.Nombre,
            Direccion = model.Direccion ?? string.Empty,
            Telefono = model.Telefono ?? string.Empty,
            Mail = model.Mail ?? string.Empty,
            EsGenerica = false
        };

        _context.Entidad.Add(entidad);
        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Entidad creada correctamente";
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var entidad = await _context.Entidad.FindAsync(id);
        if (entidad == null) return NotFound();

        var vm = new EntidadFormViewModel
        {
            Id = entidad.Id,
            Nombre = entidad.Nombre,
            Direccion = entidad.Direccion,
            Telefono = entidad.Telefono,
            Mail = entidad.Mail
        };

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(EntidadFormViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var entidad = await _context.Entidad.FindAsync(model.Id);
        if (entidad == null) return NotFound();

        entidad.Nombre = model.Nombre;
        entidad.Direccion = model.Direccion ?? string.Empty;
        entidad.Telefono = model.Telefono ?? string.Empty;
        entidad.Mail = model.Mail ?? string.Empty;

        await _context.SaveChangesAsync();

        TempData["SuccessMessage"] = "Entidad actualizada correctamente";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var entidad = await _context.Entidad.FindAsync(id);
        if (entidad != null)
        {
            _context.Entidad.Remove(entidad);
            await _context.SaveChangesAsync();
        }

        TempData["SuccessMessage"] = "Entidad eliminada";
        return RedirectToAction(nameof(Index));
    }
}
