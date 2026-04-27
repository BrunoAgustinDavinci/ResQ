using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ResQ.Infrastructure.Data;
using ResQ.Web.Models;

namespace ResQ.Web.Controllers;

[Authorize]
public class ReportesController : Controller
{
    private readonly ResQDbContext _context;

    public ReportesController(ResQDbContext context)
    {
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var formularios = await _context.Formulario
            .Include(f => f.Estado)
            .Include(f => f.Prioridad)
            .Include(f => f.UsuarioResponsable)
            .ToListAsync();

        int total = formularios.Count;

        var estadoColors = new Dictionary<string, string>
        {
            { "Sin Asignación", "secondary" },
            { "En Progreso",    "primary" },
            { "Demorado",       "danger" },
            { "Terminado",      "success" }
        };

        var prioridadColors = new Dictionary<string, string>
        {
            { "Crítico", "danger" },
            { "Alto",    "warning" },
            { "Medio",   "info" },
            { "Bajo",    "secondary" }
        };

        var porEstado = formularios
            .GroupBy(f => f.Estado?.Nombre ?? "Sin estado")
            .Select(g => new EstadisticaItemViewModel
            {
                Nombre = g.Key,
                Cantidad = g.Count(),
                Porcentaje = total > 0 ? Math.Round((double)g.Count() / total * 100, 1) : 0,
                Color = estadoColors.GetValueOrDefault(g.Key, "secondary")
            })
            .OrderByDescending(x => x.Cantidad)
            .ToList();

        var porPrioridad = formularios
            .GroupBy(f => f.Prioridad?.Nombre ?? "Sin prioridad")
            .Select(g => new EstadisticaItemViewModel
            {
                Nombre = g.Key,
                Cantidad = g.Count(),
                Porcentaje = total > 0 ? Math.Round((double)g.Count() / total * 100, 1) : 0,
                Color = prioridadColors.GetValueOrDefault(g.Key, "secondary")
            })
            .OrderByDescending(x => x.Cantidad)
            .ToList();

        var porResponsable = formularios
            .GroupBy(f => f.UsuarioResponsable != null
                ? $"{f.UsuarioResponsable.Nombre} {f.UsuarioResponsable.Apellido}"
                : "Sin asignar")
            .Select(g => new EstadisticaItemViewModel
            {
                Nombre = g.Key,
                Cantidad = g.Count(),
                Porcentaje = total > 0 ? Math.Round((double)g.Count() / total * 100, 1) : 0,
                Color = "primary"
            })
            .OrderByDescending(x => x.Cantidad)
            .ToList();

        var hace6Meses = DateTime.Now.AddMonths(-5);
        var porMes = formularios
            .Where(f => f.FechaCarga >= new DateTime(hace6Meses.Year, hace6Meses.Month, 1))
            .GroupBy(f => new { f.FechaCarga.Year, f.FechaCarga.Month })
            .Select(g => new EstadisticaMesViewModel
            {
                Mes = new DateTime(g.Key.Year, g.Key.Month, 1).ToString("MMM yyyy"),
                Cantidad = g.Count()
            })
            .OrderBy(x => x.Mes)
            .ToList();

        var terminadoNombre = "Terminado";
        var criticoNombre = "Crítico";

        var viewModel = new ReportesIndexViewModel
        {
            TotalCasos = total,
            CasosCriticos = formularios.Count(f => f.Prioridad?.Nombre == criticoNombre),
            CasosTerminados = formularios.Count(f => f.Estado?.Nombre == terminadoNombre),
            CasosEnProgreso = formularios.Count(f => f.Estado?.Nombre == "En Progreso"),
            PorEstado = porEstado,
            PorPrioridad = porPrioridad,
            PorResponsable = porResponsable,
            PorMes = porMes
        };

        return View(viewModel);
    }
}
