using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ResQ.Application.DTOs;
using ResQ.Application.Interfaces;
using ResQ.Web.Models;
using System.Globalization;

namespace ResQ.Web.Controllers;

[Authorize]
public class ReportesController : Controller
{
    private readonly IReporteService _reporteService;

    public ReportesController(IReporteService reporteService)
    {
        _reporteService = reporteService;
    }

    private static readonly Dictionary<string, string> _coloresEstado = new()
    {
        { "Sin Asignación", "secondary" },
        { "En Progreso",    "primary" },
        { "Demorado",       "danger" },
        { "Terminado",      "success" }
    };

    private static readonly Dictionary<string, string> _coloresPrioridad = new()
    {
        { "Crítico", "danger" },
        { "Alto",    "warning" },
        { "Medio",   "info" },
        { "Bajo",    "secondary" }
    };

    public async Task<IActionResult> Index(ReportesFiltroViewModel filtro)
    {
        var resultado = await _reporteService.GenerarAsync(filtro.ToDto());
        var opciones = await _reporteService.GetOpcionesFiltroAsync();

        var viewModel = new ReportesIndexViewModel
        {
            TotalCasos = resultado.TotalCasos,
            CasosCriticos = resultado.CasosCriticos,
            CasosTerminados = resultado.CasosTerminados,
            CasosEnProgreso = resultado.CasosEnProgreso,
            PorEstado = MapearConteos(resultado.PorEstado, resultado.TotalCasos, _coloresEstado),
            PorPrioridad = MapearConteos(resultado.PorPrioridad, resultado.TotalCasos, _coloresPrioridad),
            PorResponsable = MapearConteos(resultado.PorResponsable, resultado.TotalCasos, null),
            PorMes = resultado.PorMes.Select(m => new EstadisticaMesViewModel
            {
                Mes = new DateTime(m.Anio, m.Mes, 1).ToString("MMM yyyy", new CultureInfo("es-AR")),
                Cantidad = m.Cantidad
            }).ToList(),
            Filtro = filtro,
            Opciones = opciones
        };

        return View(viewModel);
    }

    private static List<EstadisticaItemViewModel> MapearConteos(
        List<ConteoDto> conteos, int total, Dictionary<string, string>? colores) =>
        conteos.Select(c => new EstadisticaItemViewModel
        {
            Nombre = c.Nombre,
            Cantidad = c.Cantidad,
            Porcentaje = total > 0 ? Math.Round((double)c.Cantidad / total * 100, 1) : 0,
            Color = colores is null ? "primary" : colores.GetValueOrDefault(c.Nombre, "secondary")
        }).ToList();
}
