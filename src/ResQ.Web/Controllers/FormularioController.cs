using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;
using ResQ.Web.Models;
using ResQ.Application.Interfaces;
using ResQ.Application.DTOs;
using ResQ.Domain.Entities;
using ResQ.Infrastructure.Data;
using System.Security.Claims;

namespace ResQ.Web.Controllers;

[Authorize]
public class FormularioController : Controller
{
    private readonly ILogger<FormularioController> _logger;
    private readonly IFormularioService _formularioService;
    private readonly ResQDbContext _context;

    public FormularioController(
        ILogger<FormularioController> logger,
        IFormularioService formularioService,
        ResQDbContext context)
    {
        _logger = logger;
        _formularioService = formularioService;
        _context = context;
    }

    public async Task<IActionResult> Create()
    {
        var viewModel = new FormularioCreateViewModel();

        // ✅ Cargar datos reales de la BD para los dropdowns
        await CargarDatosFormulario(viewModel);

        return View(viewModel);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(FormularioCreateViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await CargarDatosFormulario(model);
            return View(model);
        }

        try
        {
            int usuarioActualId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "1");

            var estadoInicial = await _context.Estado
                .FirstOrDefaultAsync(e => e.Nombre == "Sin Asignación");

            if (estadoInicial == null)
            {
                ModelState.AddModelError("", "Error: No se encontró el estado inicial en la base de datos");
                await CargarDatosFormulario(model);
                return View(model);
            }

            var formularioDto = new FormularioDto
            {
                NombreSolicitante = model.NombreSolicitante,
                MailSolicitante = model.MailSolicitante,
                TelefonoSolicitante = model.TelefonoSolicitante,
                NombreMenor = model.NombreMenor,
                DNI = model.DNI,
                FechaNacimiento = model.FechaNacimiento,
                Edad = model.Edad,
                Calle = model.Calle,
                Altura = model.Altura,
                CodigoPostal = model.CodigoPostal,
                Comentarios = model.Comentarios,
                MesaArticulacion = model.RequiereMesaArticulacion ? model.MesaArticulacion : null,
                EntidadId = model.EntidadId,
                IdEstado = estadoInicial.Id,
                IdUsuarioResponsable = usuarioActualId,
                IdPrioridad = model.PrioridadId,
                FechaCarga = DateTime.Now
            };

            var formularioCreado = await _formularioService.CreateAsync(formularioDto);

            if (model.CriteriosSeleccionados.Any())
            {
                var criterios = model.CriteriosSeleccionados.Select(criterioId => new FormularioCriterio
                {
                    IdFormulario = formularioCreado.Id,
                    IdCriterio = criterioId
                });
                await _context.FormularioCriterio.AddRangeAsync(criterios);
                await _context.SaveChangesAsync();
            }

            TempData["SuccessMessage"] = "Formulario creado correctamente";
            return RedirectToAction("Index", "Home");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al crear formulario");
            ModelState.AddModelError("", "Error al crear el formulario. Intente nuevamente.");
            await CargarDatosFormulario(model);
            return View(model);
        }
    }

    private async Task CargarDatosFormulario(FormularioCreateViewModel model)
    {
        // ✅ Cargar Entidades desde la BD
        model.Entidades = await _context.Entidad
            .Where(e => !e.EsGenerica)
            .Select(e => new EntidadViewModel
            {
                Id = e.Id,
                Nombre = e.Nombre
            })
            .ToListAsync();

        // ✅ Cargar Prioridades desde la BD
        model.Prioridades = await _context.Prioridad
            .Select(p => new PrioridadViewModel
            {
                Id = p.Id,
                Nombre = p.Nombre
            })
            .ToListAsync();

        // ✅ Cargar Grupos con sus Criterios desde la BD
        model.Grupos = await _context.Grupo
            .Include(g => g.Criterios)
            .Select(g => new GrupoViewModel
            {
                Id = g.Id,
                Nombre = g.Nombre,
                Criterios = g.Criterios.Select(c => new CriterioViewModel
                {
                    Id = c.Id,
                    Descripcion = c.Descripcion
                }).ToList()
            })
            .ToListAsync();

        model.AreasSolicitante = new List<SelectListItem>
        {
            new("Escuela (Primaria)", "escuela"),
            new("Escuela (Secundaria)", "secundaria"),
            new("Juzgado", "juzgado"),
            new("Hospital", "hospital"),
            new("Comisaría", "comisaria"),
            new("Centro de Salud", "centro_salud"),
            new("Desarrollo Social", "desarrollo_social"),
            new("Otro", "otro"),
        };
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var formulario = await _formularioService.GetByIdAsync(id);
        if (formulario == null) return NotFound();

        var criteriosActuales = await _context.FormularioCriterio
            .Where(fc => fc.IdFormulario == id)
            .Select(fc => fc.IdCriterio)
            .ToListAsync();

        var viewModel = new FormularioCreateViewModel
        {
            Id = formulario.Id,
            NombreMenor = formulario.NombreMenor ?? string.Empty,
            DNI = formulario.DNI,
            FechaNacimiento = formulario.FechaNacimiento,
            Edad = formulario.Edad,
            Calle = formulario.Calle,
            Altura = formulario.Altura,
            CodigoPostal = formulario.CodigoPostal,
            InstitucionEducativa = null,
            NombreSolicitante = formulario.NombreSolicitante,
            MailSolicitante = formulario.MailSolicitante,
            TelefonoSolicitante = formulario.TelefonoSolicitante,
            Comentarios = formulario.Comentarios,
            MesaArticulacion = formulario.MesaArticulacion,
            RequiereMesaArticulacion = formulario.MesaArticulacion != null,
            EntidadId = formulario.EntidadId,
            PrioridadId = formulario.IdPrioridad,
            CriteriosSeleccionados = criteriosActuales
        };

        await CargarDatosFormulario(viewModel);
        return View(viewModel);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(FormularioCreateViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await CargarDatosFormulario(model);
            return View(model);
        }

        try
        {
            var dto = new FormularioDto
            {
                Id = model.Id,
                NombreSolicitante = model.NombreSolicitante,
                MailSolicitante = model.MailSolicitante,
                TelefonoSolicitante = model.TelefonoSolicitante,
                NombreMenor = model.NombreMenor,
                DNI = model.DNI,
                FechaNacimiento = model.FechaNacimiento,
                Edad = model.Edad,
                Calle = model.Calle,
                Altura = model.Altura,
                CodigoPostal = model.CodigoPostal,
                Comentarios = model.Comentarios,
                MesaArticulacion = model.RequiereMesaArticulacion ? model.MesaArticulacion : null,
                EntidadId = model.EntidadId,
                IdPrioridad = model.PrioridadId
            };

            int usuarioActualId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "1");
            await _formularioService.UpdateAsync(dto, usuarioActualId);

            // Actualizar criterios: eliminar los anteriores e insertar los nuevos
            var criteriosAnteriores = _context.FormularioCriterio.Where(fc => fc.IdFormulario == model.Id);
            _context.FormularioCriterio.RemoveRange(criteriosAnteriores);

            if (model.CriteriosSeleccionados.Any())
            {
                await _context.FormularioCriterio.AddRangeAsync(
                    model.CriteriosSeleccionados.Select(cId => new FormularioCriterio
                    {
                        IdFormulario = model.Id,
                        IdCriterio = cId
                    })
                );
            }

            await _context.SaveChangesAsync();

            TempData["SuccessMessage"] = "Formulario actualizado correctamente";
            return RedirectToAction("Index", "Home");
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al editar formulario");
            ModelState.AddModelError("", "Error al guardar los cambios. Intente nuevamente.");
            await CargarDatosFormulario(model);
            return View(model);
        }
    }

    public IActionResult ExportarPlantilla()
    {
        // TODO: Implementar exportación de plantilla JSON
        return Json(new { success = false, message = "Funcionalidad en desarrollo" });
    }

    [HttpPost]
    public IActionResult ImportarFormulario()
    {
        // TODO: Implementar importación de formulario
        return Json(new { success = false, message = "Funcionalidad en desarrollo" });
    }
}