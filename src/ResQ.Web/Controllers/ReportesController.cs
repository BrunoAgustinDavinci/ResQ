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
    private readonly IExportacionService _exportacionService;

    public ReportesController(IReporteService reporteService, IExportacionService exportacionService)
    {
        _reporteService = reporteService;
        _exportacionService = exportacionService;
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

    public async Task<IActionResult> ExportarExcel(ReportesFiltroViewModel filtro)
    {
        var (resultado, filtrosAplicados) = await PrepararExportacion(filtro);
        var bytes = _exportacionService.GenerarExcel(resultado, filtrosAplicados);

        return File(bytes,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"ResQ-reporte-{DateTime.Now:yyyyMMdd-HHmm}.xlsx");
    }

    public async Task<IActionResult> ExportarPdf(ReportesFiltroViewModel filtro)
    {
        var (resultado, filtrosAplicados) = await PrepararExportacion(filtro);
        var bytes = _exportacionService.GenerarPdf(resultado, filtrosAplicados);

        return File(bytes, "application/pdf", $"ResQ-reporte-{DateTime.Now:yyyyMMdd-HHmm}.pdf");
    }

    /// <summary>
    /// Corre el mismo reporte que la pantalla y ademas traduce los ids de los
    /// filtros a texto legible, para que el archivo deje constancia de sobre
    /// que recorte de datos se generaron los numeros.
    /// </summary>
    private async Task<(ReporteResultadoDto, List<FiltroAplicadoDto>)> PrepararExportacion(
        ReportesFiltroViewModel filtro)
    {
        var resultado = await _reporteService.GenerarAsync(filtro.ToDto());
        var opciones = await _reporteService.GetOpcionesFiltroAsync();

        var aplicados = new List<FiltroAplicadoDto>();

        void Agregar(string campo, string? valor)
        {
            if (!string.IsNullOrWhiteSpace(valor))
                aplicados.Add(new FiltroAplicadoDto { Campo = campo, Valor = valor });
        }

        static string? NombreDe(List<OpcionDto> opciones, int? id) =>
            id.HasValue ? opciones.FirstOrDefault(o => o.Id == id.Value)?.Nombre : null;

        Agregar("Criterio de evaluación", NombreDe(opciones.Criterios, filtro.CriterioId));
        Agregar("Institución", NombreDe(opciones.Entidades, filtro.EntidadId));
        Agregar("Responsable", NombreDe(opciones.Responsables, filtro.ResponsableId));
        Agregar("Estado", NombreDe(opciones.Estados, filtro.EstadoId));
        Agregar("Prioridad", NombreDe(opciones.Prioridades, filtro.PrioridadId));
        Agregar("Zona (código postal)", filtro.CodigoPostal);

        if (filtro.EdadMin.HasValue || filtro.EdadMax.HasValue)
        {
            Agregar("Edad", filtro.EdadMin.HasValue && filtro.EdadMax.HasValue
                ? $"entre {filtro.EdadMin} y {filtro.EdadMax} años"
                : filtro.EdadMin.HasValue
                    ? $"desde {filtro.EdadMin} años"
                    : $"hasta {filtro.EdadMax} años");
        }

        if (filtro.FechaDesde.HasValue || filtro.FechaHasta.HasValue)
        {
            var desde = filtro.FechaDesde?.ToString("dd/MM/yyyy");
            var hasta = filtro.FechaHasta?.ToString("dd/MM/yyyy");
            Agregar("Fecha de carga", desde is not null && hasta is not null
                ? $"entre {desde} y {hasta}"
                : desde is not null ? $"desde {desde}" : $"hasta {hasta}");
        }

        return (resultado, aplicados);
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
