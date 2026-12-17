using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;
using ResQ.Web.Models;
using ResQ.Application.Interfaces;
using ResQ.Application.DTOs;
using System.Globalization;
using System.Security.Claims;

namespace ResQ.Web.Controllers;

[Authorize]
public class FormularioController : Controller
{
    private readonly ILogger<FormularioController> _logger;
    private readonly IFormularioService _formularioService;
    private readonly IImportacionService _importacionService;
    private readonly ICatalogoService _catalogoService;
    private readonly IFormularioExternoService _formularioExternoService;

    public FormularioController(
        ILogger<FormularioController> logger,
        IFormularioService formularioService,
        IImportacionService importacionService,
        ICatalogoService catalogoService,
        IFormularioExternoService formularioExternoService)
    {
        _logger = logger;
        _formularioService = formularioService;
        _importacionService = importacionService;
        _catalogoService = catalogoService;
        _formularioExternoService = formularioExternoService;
    }

    private static double? Coordenada(string? texto, double limite) =>
        double.TryParse(texto, NumberStyles.Float, CultureInfo.InvariantCulture, out var valor) && Math.Abs(valor) <= limite
            ? valor
            : null;

    private int UsuarioActualId =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 1;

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
            Latitud = formulario.Latitud?.ToString(CultureInfo.InvariantCulture),
            Longitud = formulario.Longitud?.ToString(CultureInfo.InvariantCulture),
            Localidad = formulario.Localidad,
            IdDepartamentoGeoref = formulario.IdDepartamentoGeoref,
            NombreSolicitante = formulario.NombreSolicitante,
            MailSolicitante = formulario.MailSolicitante,
            TelefonoSolicitante = formulario.TelefonoSolicitante,
            Comentarios = formulario.Comentarios,
            RequiereMesaArticulacion = formulario.MesaArticulacion,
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
                Latitud = Coordenada(model.Latitud, 90),
                Longitud = Coordenada(model.Longitud, 180),
                Localidad = model.Localidad,
                IdDepartamentoGeoref = model.IdDepartamentoGeoref,
                Comentarios = model.Comentarios,
                MesaArticulacion = model.RequiereMesaArticulacion,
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
    /// Sube la hoja de respuestas del Google Form: las filas validas quedan como
    /// pendientes en la Bandeja de situaciones (donde se revisan de a una) y las
    /// que tienen errores se listan con su motivo. No se crea ningun caso aca.
    /// </summary>
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ImportarArchivo(IFormFile? archivo)
    {
        var (resultado, mensaje) = await LeerYValidarArchivoAsync(archivo);
        if (resultado is null) return Json(new { success = false, message = mensaje });

        var validas = resultado.Filas.Where(f => f.Valida).ToList();
        var omitidos = resultado.Filas.Where(f => !f.Valida)
            .Select(f => (f.Fila, Texto: $"Fila {f.Fila}: {string.Join(" ", f.Errores)}"))
            .ToList();

        var cargados = validas.Count;
        if (validas.Count > 0)
        {
            var guardado = await _formularioExternoService.ImportarAsync(validas.Select(AExterno).ToList(), UsuarioActualId);
            if (!guardado.Exito) return Json(new { success = false, message = guardado.Motivo });

            // Los que ya existían (o se repetían en el archivo) se saltean y se informan.
            omitidos.AddRange(guardado.IndicesOmitidos.Select(i =>
                (validas[i].Fila, $"Fila {validas[i].Fila}: ya existe un caso o un pedido pendiente con ese DNI.")));
            cargados -= guardado.IndicesOmitidos.Count;
        }

        return Json(new { success = true, cargados, omitidos = omitidos.OrderBy(o => o.Fila).Select(o => o.Texto).ToList() });
    }

    private static FormularioExternoDto AExterno(FilaImportadaDto fila) => new()
    {
        NombreSolicitante = fila.NombreSolicitante,
        MailSolicitante = fila.MailSolicitante,
        TelefonoSolicitante = fila.TelefonoSolicitante,
        NombreMenor = fila.NombreMenor,
        DNI = fila.DNI,
        FechaNacimiento = fila.FechaNacimiento,
        Edad = fila.Edad,
        Calle = fila.Calle,
        Altura = fila.Altura ?? string.Empty,
        // Si el formulario no trae codigo postal, queda el de San Miguel centro (se corrige desde el detalle).
        CodigoPostal = fila.CodigoPostal ?? ValidacionImportacion.CodigoPostalPorDefecto,
        Comentarios = fila.Comentarios,
        MesaArticulacion = fila.MesaArticulacion,
        EntidadId = fila.EntidadId,
        FechaEnvio = fila.FechaCarga ?? default,
        Avisos = fila.Advertencias,
        Criterios = fila.CriteriosSeleccionados
    };

    /// <summary>Lee el archivo y aplica a cada fila las mismas reglas que el alta.</summary>
    private async Task<(ImportacionResultadoDto? Resultado, string? Mensaje)> LeerYValidarArchivoAsync(IFormFile? archivo)
    {
        if (archivo is null || archivo.Length == 0)
            return (null, "No se seleccionó ningún archivo.");
        if (!Path.GetExtension(archivo.FileName).Equals(".xlsx", StringComparison.OrdinalIgnoreCase))
            return (null, "El archivo debe ser un Excel .xlsx (descargar la hoja de respuestas del Google Form como Excel).");
        if (archivo.Length > TamanoMaximoImportacion)
            return (null, "El archivo supera el tamaño máximo de 5 MB.");

        try
        {
            using var stream = new MemoryStream();
            await archivo.CopyToAsync(stream);
            stream.Position = 0;

            var resultado = _importacionService.Leer(stream, await CargarDatosMaestros());
            if (!resultado.Exito) return (null, string.Join(" ", resultado.Errores));

            foreach (var caso in resultado.Filas)
                ValidacionImportacion.Validar(caso);

            return (resultado, null);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al leer el Excel de importacion");
            return (null, "No se pudo leer el archivo. Verificar que sea la hoja de respuestas del Google Form.");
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
