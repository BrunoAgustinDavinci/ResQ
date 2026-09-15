using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using ResQ.Web.Models;
using ResQ.Application.Interfaces;
using ResQ.Application.DTOs;
using System.Security.Claims;

namespace ResQ.Web.Controllers;

[Authorize]
public class FormularioController : Controller
{
    private readonly ILogger<FormularioController> _logger;
    private readonly IFormularioService _formularioService;
    private readonly IImportacionService _importacionService;
    private readonly ICatalogoService _catalogoService;

    public FormularioController(
        ILogger<FormularioController> logger,
        IFormularioService formularioService,
        IImportacionService importacionService,
        ICatalogoService catalogoService)
    {
        _logger = logger;
        _formularioService = formularioService;
        _importacionService = importacionService;
        _catalogoService = catalogoService;
    }

    private int UsuarioActualId =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 1;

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
            var estadoInicial = await _catalogoService.GetEstadoInicialAsync();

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
                IdUsuarioResponsable = UsuarioActualId,
                IdPrioridad = model.PrioridadId,
                FechaCarga = DateTime.Now
            };

            var formularioCreado = await _formularioService.CreateAsync(formularioDto);

            if (model.CriteriosSeleccionados.Any())
            {
                await _formularioService.ReemplazarCriteriosAsync(
                    formularioCreado.Id, model.CriteriosSeleccionados);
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
        var entidades = await _catalogoService.GetEntidadesAsync();
        var prioridades = await _catalogoService.GetPrioridadesAsync();
        var grupos = await _catalogoService.GetGruposConCriteriosAsync();

        model.Entidades = entidades
            .Select(e => new EntidadViewModel { Id = e.Id, Nombre = e.Nombre })
            .ToList();

        model.Prioridades = prioridades
            .Select(p => new PrioridadViewModel { Id = p.Id, Nombre = p.Nombre })
            .ToList();

        model.Grupos = grupos
            .Select(g => new GrupoViewModel
            {
                Id = g.Id,
                Nombre = g.Nombre,
                Criterios = g.Criterios
                    .Select(c => new CriterioViewModel { Id = c.Id, Descripcion = c.Nombre })
                    .ToList()
            })
            .ToList();

        model.AreasSolicitante = AreasSolicitanteDisponibles.ToList();
    }

    /// <summary>
    /// Unica definicion de las areas solicitantes. La usan el desplegable del
    /// formulario y la plantilla de importacion: si estuvieran duplicadas, una
    /// plantilla podria ofrecer un area que la pantalla no acepta.
    /// </summary>
    private static readonly SelectListItem[] AreasSolicitanteDisponibles =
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

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var formulario = await _formularioService.GetByIdAsync(id);
        if (formulario == null) return NotFound();

        var criteriosActuales = await _formularioService.GetCriteriosIdsAsync(id);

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

            await _formularioService.UpdateAsync(dto, UsuarioActualId);
            await _formularioService.ReemplazarCriteriosAsync(model.Id, model.CriteriosSeleccionados);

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

    public async Task<IActionResult> ExportarPlantilla()
    {
        var maestros = await CargarDatosMaestros();
        var bytes = _importacionService.GenerarPlantilla(maestros);

        return File(bytes,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            "ResQ-plantilla-carga-situacion.xlsx");
    }

    /// <summary>
    /// Lee el Excel y devuelve los datos para que el JS los vuelque en el
    /// formulario en pantalla. No guarda nada: la persona revisa lo importado y
    /// recien al apretar Guardar corren las validaciones y se crea el caso.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> ImportarFormulario(IFormFile? archivo)
    {
        if (archivo is null || archivo.Length == 0)
            return Json(new { success = false, message = "No se seleccionó ningún archivo." });

        if (!Path.GetExtension(archivo.FileName).Equals(".xlsx", StringComparison.OrdinalIgnoreCase))
            return Json(new { success = false, message = "El archivo debe ser un Excel .xlsx. Descargá la plantilla." });

        if (archivo.Length > 5 * 1024 * 1024)
            return Json(new { success = false, message = "El archivo supera el tamaño máximo de 5 MB." });

        try
        {
            var maestros = await CargarDatosMaestros();

            using var stream = new MemoryStream();
            await archivo.CopyToAsync(stream);
            stream.Position = 0;

            var resultado = _importacionService.Leer(stream, maestros);

            if (!resultado.Exito)
                return Json(new { success = false, message = string.Join(" ", resultado.Errores) });

            return Json(new
            {
                success = true,
                advertencias = resultado.Advertencias,
                datos = resultado.Datos
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al importar formulario desde Excel");
            return Json(new { success = false, message = "No se pudo leer el archivo. Verificá que uses la plantilla." });
        }
    }

    private async Task<DatosMaestrosDto> CargarDatosMaestros()
    {
        var grupos = await _catalogoService.GetGruposConCriteriosAsync();

        return new DatosMaestrosDto
        {
            Entidades = await _catalogoService.GetEntidadesAsync(),
            Prioridades = (await _catalogoService.GetPrioridadesAsync())
                .Select(p => new OpcionDto { Id = p.Id, Nombre = p.Nombre })
                .ToList(),

            // El area es un valor de texto en el formulario, no una tabla. Se reusa
            // la misma lista que alimenta el desplegable para que plantilla y
            // pantalla no puedan desincronizarse.
            AreasSolicitante = AreasSolicitanteDisponibles
                .Select(a => new OpcionTextoDto { Valor = a.Value, Nombre = a.Text })
                .ToList(),

            Criterios = grupos
                .SelectMany(g => g.Criterios.Select(c => new CriterioConGrupoDto
                {
                    Id = c.Id,
                    Grupo = g.Nombre,
                    Descripcion = c.Nombre
                }))
                .ToList()
        };
    }
}