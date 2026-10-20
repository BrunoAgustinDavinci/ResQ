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

    }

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
            await _formularioService.ReemplazarCriteriosAsync(model.Id, model.CriteriosSeleccionados, UsuarioActualId);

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

    private const long TamanoMaximoImportacion = 5 * 1024 * 1024;

    /// <summary>
    /// Importacion desde la hoja de respuestas del Google Form: primer paso.
    /// Lee el archivo y devuelve cada caso detectado con sus errores y avisos,
    /// para mostrarlos en una vista previa. No guarda nada.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> ImportarPreview(IFormFile? archivo)
    {
        var (resultado, mensaje) = await LeerYValidarArchivoAsync(archivo);
        if (resultado is null) return Json(new { success = false, message = mensaje });

        var prioridades = await _catalogoService.GetPrioridadesAsync();
        var responsables = await _catalogoService.GetUsuariosAsync();

        return Json(new
        {
            success = true,
            filas = resultado.Filas.Select(f => new
            {
                fila = f.Fila,
                nombreMenor = f.NombreMenor,
                dni = f.DNI,
                domicilio = $"{f.Calle} {f.Altura}".Trim(),
                entidad = f.NombreEntidad,
                criterios = f.CriteriosSeleccionados.Count,
                errores = f.Errores,
                advertencias = f.Advertencias,
                dniDuplicado = f.DniDuplicado,
                valida = f.Valida
            }),
            prioridades = prioridades.Select(p => new { p.Id, p.Nombre }),
            responsables = responsables.Select(u => new { u.Id, u.Nombre }),
            responsablePorDefecto = UsuarioActualId
        });
    }

    /// <summary>
    /// Segundo paso: vuelve a leer y validar el archivo (no se confia en lo que
    /// mostro la vista previa) y crea los casos elegidos. Una fila que falla no
    /// frena a las demas.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ImportarConfirmar(IFormFile? archivo, int prioridadId, int responsableId, int[]? filas)
    {
        if (filas is null || filas.Length == 0)
            return Json(new { success = false, message = "No hay casos seleccionados para crear." });

        if (!(await _catalogoService.GetPrioridadesAsync()).Any(p => p.Id == prioridadId))
            return Json(new { success = false, message = "Elegí una prioridad." });
        if (!(await _catalogoService.GetUsuariosAsync()).Any(u => u.Id == responsableId))
            return Json(new { success = false, message = "Elegí un responsable." });

        var estadoInicial = await _catalogoService.GetEstadoInicialAsync();
        if (estadoInicial is null)
            return Json(new { success = false, message = "No se encontró el estado inicial en la base de datos." });

        var (resultado, mensaje) = await LeerYValidarArchivoAsync(archivo);
        if (resultado is null) return Json(new { success = false, message = mensaje });

        var creados = 0;
        var omitidos = new List<string>();

        foreach (var caso in resultado.Filas.Where(f => filas.Contains(f.Fila)))
        {
            if (!caso.Valida)
            {
                omitidos.Add($"Fila {caso.Fila}: {string.Join(" ", caso.Errores)}");
                continue;
            }

            try
            {
                var creado = await _formularioService.CreateAsync(new FormularioDto
                {
                    NombreSolicitante = caso.NombreSolicitante,
                    MailSolicitante = caso.MailSolicitante,
                    TelefonoSolicitante = caso.TelefonoSolicitante,
                    NombreMenor = caso.NombreMenor,
                    DNI = caso.DNI,
                    FechaNacimiento = caso.FechaNacimiento,
                    Edad = caso.Edad,
                    Calle = caso.Calle,
                    Altura = caso.Altura ?? string.Empty,
                    CodigoPostal = ValidacionImportacion.CodigoPostalPorDefecto,
                    Comentarios = caso.Comentarios,
                    MesaArticulacion = caso.MesaArticulacion,
                    EntidadId = caso.EntidadId,
                    IdEstado = estadoInicial.Id,
                    IdUsuarioResponsable = responsableId,
                    IdPrioridad = prioridadId,
                    FechaCarga = caso.FechaCarga ?? DateTime.Now
                });

                if (caso.CriteriosSeleccionados.Count > 0)
                    await _formularioService.ReemplazarCriteriosAsync(creado.Id, caso.CriteriosSeleccionados);

                creados++;
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al crear el caso de la fila {Fila} de la importacion", caso.Fila);
                omitidos.Add($"Fila {caso.Fila}: no se pudo guardar.");
            }
        }

        return Json(new { success = true, creados, omitidos });
    }

    /// <summary>Lee el archivo, aplica las reglas del alta a cada fila y marca los DNI que ya existen.</summary>
    private async Task<(ImportacionResultadoDto? Resultado, string? Mensaje)> LeerYValidarArchivoAsync(IFormFile? archivo)
    {
        if (archivo is null || archivo.Length == 0)
            return (null, "No se seleccionó ningún archivo.");
        if (!Path.GetExtension(archivo.FileName).Equals(".xlsx", StringComparison.OrdinalIgnoreCase))
            return (null, "El archivo debe ser un Excel .xlsx (descargá la hoja de respuestas del Google Form como Excel).");
        if (archivo.Length > TamanoMaximoImportacion)
            return (null, "El archivo supera el tamaño máximo de 5 MB.");

        try
        {
            using var stream = new MemoryStream();
            await archivo.CopyToAsync(stream);
            stream.Position = 0;

            var resultado = _importacionService.Leer(stream, await CargarDatosMaestros());
            if (!resultado.Exito) return (null, string.Join(" ", resultado.Errores));

            // El DNI esta cifrado en la base (con IV al azar), asi que no se puede
            // buscar por SQL: se compara contra los casos ya descifrados.
            var existentes = new Dictionary<string, int>();
            foreach (var f in await _formularioService.GetAllAsync())
            {
                var digitos = new string((f.DNI ?? string.Empty).Where(char.IsDigit).ToArray());
                if (digitos.Length > 0) existentes.TryAdd(digitos, f.Id);
            }

            foreach (var caso in resultado.Filas)
            {
                ValidacionImportacion.Validar(caso);

                var digitos = new string(caso.DNI.Where(char.IsDigit).ToArray());
                if (existentes.TryGetValue(digitos, out var idExistente))
                {
                    caso.DniDuplicado = true;
                    caso.Advertencias.Add($"Ya existe un caso con este DNI (#SIT-{idExistente:D3}).");
                }
            }

            return (resultado, null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al leer el Excel de importacion");
            return (null, "No se pudo leer el archivo. Verificá que sea la hoja de respuestas del Google Form.");
        }
    }

    private async Task<DatosMaestrosDto> CargarDatosMaestros()
    {
        var grupos = await _catalogoService.GetGruposConCriteriosAsync();
        var todas = await _catalogoService.GetEntidadesAsync(soloNoGenericas: false);
        var comunes = await _catalogoService.GetEntidadesAsync();

        return new DatosMaestrosDto
        {
            Entidades = comunes,
            EntidadGenericaId = todas.FirstOrDefault(e => comunes.All(c => c.Id != e.Id))?.Id,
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