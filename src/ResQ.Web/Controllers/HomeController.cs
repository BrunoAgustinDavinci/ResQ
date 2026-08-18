using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ResQ.Web.Models;
using ResQ.Application.Interfaces;
using ResQ.Domain.Entities;
using ResQ.Infrastructure.Data;
using System.Diagnostics;
using System.Security.Claims;

namespace ResQ.Web.Controllers;

[Authorize]
public class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;
    private readonly IFormularioService _formularioService;
    private readonly ResQDbContext _context;

    public HomeController(
        ILogger<HomeController> logger,
        IFormularioService formularioService,
        ResQDbContext context)
    {
        _logger = logger;
        _formularioService = formularioService;
        _context = context;
    }

    public async Task<IActionResult> Index(string? searchTerm, int? estadoId, int? prioridadId, int? responsableId)
    {
        try
        {
            var formularios = await _formularioService.GetAllAsync();

            _logger.LogInformation($"Total formularios obtenidos: {formularios.Count()}");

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

            var listaFormularios = formularios.ToList();

            // Cards con IdEstado para agrupar en las columnas
            var cards = listaFormularios.Select(f => (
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

            // Estados de la BD para armar columnas y filtros
            var estadosDb = await _context.Estado.ToListAsync();

            var columnas = estadosDb
                .Select(e => CrearColumna(
                    e.Id,
                    e.Nombre,
                    cards.Where(c => c.EstadoId == e.Id).Select(c => c.Card)
                ))
                .ToList();

            var prioridades = await _context.Prioridad
                .Select(p => new PrioridadViewModel { Id = p.Id, Nombre = p.Nombre })
                .ToListAsync();

            var usuarios = await _context.Usuario
                .Select(u => new UsuarioViewModel
                {
                    Id = u.Id,
                    NombreCompleto = u.Nombre + " " + u.Apellido
                })
                .ToListAsync();

            var viewModel = new HomeIndexViewModel
            {
                SearchTerm = searchTerm,
                EstadoId = estadoId,
                PrioridadId = prioridadId,
                ResponsableId = responsableId,
                Columnas = columnas,
                Estados = estadosDb.Select(e => new EstadoViewModel { Id = e.Id, Nombre = e.Nombre }).ToList(),
                Prioridades = prioridades,
                Usuarios = usuarios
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
            int usuarioId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "1");

            await _formularioService.CambiarEstadoAsync(
                request.FormularioId,
                request.NuevoEstadoId,
                usuarioId,
                "Estado cambiado desde el tablero Kanban"
            );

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

            if (formulario == null)
                return NotFound();

            ViewBag.Usuarios = await _context.Usuario
                .Select(u => new UsuarioViewModel { Id = u.Id, NombreCompleto = u.Nombre + " " + u.Apellido })
                .ToListAsync();

            ViewBag.Adjuntos = await _context.Adjunto
                .Where(a => a.IdFormulario == id)
                .ToListAsync();

            ViewBag.Historial = await _context.Historial
                .Include(h => h.Usuario)
                .Include(h => h.HistorialDetalles)
                .Where(h => h.IdFormulario == id)
                .OrderByDescending(h => h.FechaCambio)
                .ToListAsync();

            return PartialView("_SituacionDetalle", formulario);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Error al cargar detalle de situación {id}");
            return StatusCode(500, "Error al cargar los detalles");
        }
    }

    [HttpPost]
    public async Task<IActionResult> AsignarResponsable([FromBody] AsignarResponsableRequest request)
    {
        try
        {
            int usuarioActualId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "1");
            await _formularioService.AsignarResponsableAsync(request.FormularioId, request.UsuarioId, usuarioActualId);
            return Json(new { success = true });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al asignar responsable");
            return Json(new { success = false, message = ex.Message });
        }
    }

    private static readonly string[] _tiposPermitidos = { ".pdf", ".jpg", ".jpeg", ".png", ".gif", ".doc", ".docx" };
    private const long _tamanoMaximoBytes = 5 * 1024 * 1024; // 5 MB

    [HttpPost]
    public async Task<IActionResult> SubirAdjunto(int formularioId, IFormFile archivo)
    {
        try
        {
            if (archivo == null || archivo.Length == 0)
                return Json(new { success = false, message = "Archivo vacío." });

            if (archivo.Length > _tamanoMaximoBytes)
                return Json(new { success = false, message = "El archivo supera el tamaño máximo de 5 MB." });

            var extension = Path.GetExtension(archivo.FileName).ToLowerInvariant();
            if (!_tiposPermitidos.Contains(extension))
                return Json(new { success = false, message = "Solo se permiten archivos PDF, imágenes (JPG, PNG, GIF) y documentos Word." });

            var nombreSeguro = Path.GetFileNameWithoutExtension(archivo.FileName)
                .Replace(" ", "_") + extension;

            var carpeta = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads", formularioId.ToString());
            Directory.CreateDirectory(carpeta);

            var ruta = Path.Combine(carpeta, nombreSeguro);

            using (var stream = new FileStream(ruta, FileMode.Create))
                await archivo.CopyToAsync(stream);

            _context.Adjunto.Add(new Adjunto
            {
                IdFormulario = formularioId,
                Nombre = nombreSeguro,
                Ruta = $"/uploads/{formularioId}/{nombreSeguro}"
            });
            await _context.SaveChangesAsync();

            return Json(new { success = true });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al subir adjunto");
            return Json(new { success = false, message = ex.Message });
        }
    }

    [HttpPost]
    public async Task<IActionResult> EliminarAdjunto([FromBody] int adjuntoId)
    {
        try
        {
            var adjunto = await _context.Adjunto.FindAsync(adjuntoId);
            if (adjunto == null) return Json(new { success = false });

            var rutaFisica = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", adjunto.Ruta.TrimStart('/'));
            if (System.IO.File.Exists(rutaFisica))
                System.IO.File.Delete(rutaFisica);

            _context.Adjunto.Remove(adjunto);
            await _context.SaveChangesAsync();

            return Json(new { success = true });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al eliminar adjunto");
            return Json(new { success = false, message = ex.Message });
        }
    }

    public IActionResult Privacy() => View();

    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error() =>
        View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });

    private static KanbanColumnaViewModel CrearColumna(int estadoId, string estadoNombre, IEnumerable<SituacionCardViewModel> situaciones)
    {
        var (color, badge, esFinal) = estadoNombre switch
        {
            "Sin Asignación" => ("#cbd5e1", "secondary", false),
            "En Progreso"    => ("#4c8dff", "primary",   false),
            "Demorado"       => ("#ba1a1a", "danger",     false),
            "Terminado"      => ("#198754", "success",    true),
            _                => ("#cbd5e1", "secondary",  false)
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
