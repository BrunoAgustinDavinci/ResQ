using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ResQ.Application.Interfaces;
using ResQ.Web.Models;
using System.Diagnostics;
using System.Security.Claims;

namespace ResQ.Web.Controllers;

[Authorize]
public class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;
    private readonly IFormularioService _formularioService;
    private readonly ICatalogoService _catalogoService;
    private readonly IAdjuntoService _adjuntoService;
    private readonly IHistorialService _historialService;

    public HomeController(
        ILogger<HomeController> logger,
        IFormularioService formularioService,
        ICatalogoService catalogoService,
        IAdjuntoService adjuntoService,
        IHistorialService historialService)
    {
        _logger = logger;
        _formularioService = formularioService;
        _catalogoService = catalogoService;
        _adjuntoService = adjuntoService;
        _historialService = historialService;
    }

    private int UsuarioActualId =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 1;

    public async Task<IActionResult> Index(string? searchTerm, int? estadoId, int? prioridadId, int? responsableId)
    {
        try
        {
            var formularios = await _formularioService.GetAllAsync();

            if (!string.IsNullOrEmpty(searchTerm))
            {
                formularios = formularios.Where(f =>
                    f.Id.ToString().Contains(searchTerm) ||
                    (f.NombreMenor != null && f.NombreMenor.Contains(searchTerm, StringComparison.OrdinalIgnoreCase))
                );
            }

            if (estadoId.HasValue)
                formularios = formularios.Where(f => f.IdEstado == estadoId.Value);

            if (prioridadId.HasValue)
                formularios = formularios.Where(f => f.IdPrioridad == prioridadId.Value);

            if (responsableId.HasValue)
                formularios = formularios.Where(f => f.IdUsuarioResponsable == responsableId.Value);

            // Se conserva el IdEstado junto a cada card para agruparlas por columna.
            var cards = formularios.Select(f => (
                Card: new SituacionCardViewModel
                {
                    Id = f.Id,
                    NombreMenor = f.NombreMenor ?? "Sin nombre",
                    FechaCarga = f.FechaCarga,
                    NombreResponsable = f.NombreResponsable,
                    NombrePrioridad = f.NombrePrioridad ?? "Sin prioridad",
                    ClasePrioridad = ObtenerClasePrioridad(f.NombrePrioridad),
                    TipoGrupo = f.TipoGrupo
                },
                EstadoId: f.IdEstado
            )).ToList();

            var estados = await _catalogoService.GetEstadosAsync();
            var prioridades = await _catalogoService.GetPrioridadesAsync();
            var usuarios = await _catalogoService.GetUsuariosAsync();

            var viewModel = new HomeIndexViewModel
            {
                SearchTerm = searchTerm,
                EstadoId = estadoId,
                PrioridadId = prioridadId,
                ResponsableId = responsableId,
                Columnas = estados
                    .Select(e => CrearColumna(e.Id, e.Nombre,
                        cards.Where(c => c.EstadoId == e.Id).Select(c => c.Card)))
                    .ToList(),
                Estados = estados.Select(e => new EstadoViewModel { Id = e.Id, Nombre = e.Nombre }).ToList(),
                Prioridades = prioridades.Select(p => new PrioridadViewModel { Id = p.Id, Nombre = p.Nombre }).ToList(),
                Usuarios = usuarios.Select(u => new UsuarioViewModel { Id = u.Id, NombreCompleto = u.Nombre }).ToList()
            };

            return View(viewModel);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al cargar situaciones");
            return View(new HomeIndexViewModel());
        }
    }

    [HttpPost]
    public async Task<IActionResult> CambiarEstado([FromBody] CambiarEstadoRequest request)
    {
        try
        {
            await _formularioService.CambiarEstadoAsync(
                request.FormularioId,
                request.NuevoEstadoId,
                UsuarioActualId,
                "Estado cambiado desde el tablero Kanban");

            return Json(new { success = true });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al cambiar estado");
            return Json(new { success = false, message = ex.Message });
        }
    }

    public async Task<IActionResult> GetSituacionDetalle(int id)
    {
        try
        {
            var formulario = await _formularioService.GetByIdAsync(id);
            if (formulario == null) return NotFound();

            var usuarios = await _catalogoService.GetUsuariosAsync();

            ViewBag.Usuarios = usuarios
                .Select(u => new UsuarioViewModel { Id = u.Id, NombreCompleto = u.Nombre })
                .ToList();
            ViewBag.Adjuntos = await _adjuntoService.GetPorFormularioAsync(id);
            ViewBag.Historial = await _historialService.GetPorFormularioAsync(id);

            return PartialView("_SituacionDetalle", formulario);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al cargar detalle de situación {Id}", id);
            return StatusCode(500, "Error al cargar los detalles");
        }
    }

    [HttpPost]
    public async Task<IActionResult> AsignarResponsable([FromBody] AsignarResponsableRequest request)
    {
        try
        {
            await _formularioService.AsignarResponsableAsync(
                request.FormularioId, request.UsuarioId, UsuarioActualId);
            return Json(new { success = true });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al asignar responsable");
            return Json(new { success = false, message = ex.Message });
        }
    }

    [HttpPost]
    public async Task<IActionResult> SubirAdjunto(int formularioId, IFormFile? archivo)
    {
        try
        {
            if (archivo is null || archivo.Length == 0)
                return Json(new { success = false, message = "Archivo vacío." });

            using var contenido = archivo.OpenReadStream();
            var resultado = await _adjuntoService.GuardarAsync(
                formularioId, archivo.FileName, archivo.Length, contenido);

            return Json(new { success = resultado.Exito, message = resultado.Motivo });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al subir adjunto");
            return Json(new { success = false, message = "No se pudo guardar el archivo." });
        }
    }

    [HttpPost]
    public async Task<IActionResult> EliminarAdjunto([FromBody] int adjuntoId)
    {
        try
        {
            var resultado = await _adjuntoService.EliminarAsync(adjuntoId);
            return Json(new { success = resultado.Exito, message = resultado.Motivo });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al eliminar adjunto");
            return Json(new { success = false, message = "No se pudo eliminar el adjunto." });
        }
    }

    public IActionResult Privacy() => View();

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });

    /// <summary>
    /// Color y badge de cada columna del tablero, mapeados por nombre de estado.
    /// Sigue acá y no en la base porque moverlo es DT-05 en el plan de
    /// seguimiento, que requiere cambio de esquema. Es presentación pura, así
    /// que la capa Web es el lugar correcto mientras siga hardcodeado.
    /// </summary>
    private static KanbanColumnaViewModel CrearColumna(
        int estadoId, string estadoNombre, IEnumerable<SituacionCardViewModel> situaciones)
    {
        var (color, badge, esFinal) = estadoNombre switch
        {
            "Sin Asignación" => ("#cbd5e1", "secondary", false),
            "En Progreso"    => ("#4c8dff", "primary",   false),
            "Demorado"       => ("#ba1a1a", "danger",    false),
            "Terminado"      => ("#198754", "success",   true),
            _                => ("#cbd5e1", "secondary", false)
        };

        return new KanbanColumnaViewModel
        {
            EstadoId = estadoId,
            Titulo = estadoNombre,
            Color = color,
            Badge = badge,
            EsEstadoFinal = esFinal,
            Situaciones = situaciones.ToList()
        };
    }

    private static string ObtenerClasePrioridad(string? prioridad) => prioridad?.ToLower() switch
    {
        "crítico" => "badge-alta",
        "alto"    => "badge-alta",
        "medio"   => "badge-media",
        "bajo"    => "badge-baja",
        _         => "badge-media"
    };
}

public class CambiarEstadoRequest
{
    public int FormularioId { get; set; }
    public int NuevoEstadoId { get; set; }
}

public class AsignarResponsableRequest
{
    public int FormularioId { get; set; }
    public int UsuarioId { get; set; }
}
