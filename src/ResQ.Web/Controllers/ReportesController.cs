using ResQ.Domain.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ResQ.Application.DTOs;
using ResQ.Application.Interfaces;
using ResQ.Web.Models;
using System.Globalization;

namespace ResQ.Web.Controllers;

[Authorize(Roles = RolesSistema.Supervisor)]
public class ReportesController : Controller
{
    private readonly IReporteService _reporteService;
    private readonly IExportacionService _exportacionService;

    public ReportesController(IReporteService reporteService, IExportacionService exportacionService)
    {
        _reporteService = reporteService;
        _exportacionService = exportacionService;
    }

    public async Task<IActionResult> Index(ReportesFiltroViewModel filtro)
    {
        var resultado = await _reporteService.GenerarAsync(filtro.ToDto());
        var opciones = await _reporteService.GetOpcionesFiltroAsync();

        var viewModel = new ReportesIndexViewModel
        {
            TotalCasos = resultado.TotalCasos,
            CasosCriticos = resultado.CasosCriticos,
            TarjetasEstado = MapearConteos(resultado.CasosPorEstado, resultado.TotalCasos),
            // Los colores vienen de Estado/Prioridad en la base (DT-05).
            PorEstado = MapearConteos(resultado.PorEstado, resultado.TotalCasos),
            PorPrioridad = MapearConteos(resultado.PorPrioridad, resultado.TotalCasos),
            PorResponsable = MapearConteos(resultado.PorResponsable, resultado.TotalCasos),
            PorGrupo = resultado.PorGrupo.Select(g => new GrupoEstadisticaViewModel
            {
                Nombre = g.Nombre,
                Casos = g.Casos,
                Criterios = MapearConteos(g.Criterios, resultado.TotalCasos)
            }).ToList(),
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

    public async Task<IActionResult> ExportarExcel(ReportesFiltroViewModel filtro, List<string> orden)
    {
        var (resultado, filtrosAplicados) = await PrepararExportacion(filtro, orden);
        var bytes = _exportacionService.GenerarExcel(resultado, filtrosAplicados);

        return File(bytes,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"ResQ-reporte-{DateTime.Now:yyyyMMdd-HHmm}.xlsx");
    }

    public async Task<IActionResult> ExportarPdf(ReportesFiltroViewModel filtro, List<string> orden)
    {
        var (resultado, filtrosAplicados) = await PrepararExportacion(filtro, orden);
        var bytes = _exportacionService.GenerarPdf(resultado, filtrosAplicados);

        return File(bytes, "application/pdf", $"ResQ-reporte-{DateTime.Now:yyyyMMdd-HHmm}.pdf");
    }

    /// <summary>
    /// Corre el mismo reporte que la pantalla y ademas traduce los ids de los
    /// filtros a texto legible, para que el archivo deje constancia de sobre
    /// que recorte de datos se generaron los numeros.
    /// </summary>
    private async Task<(ReporteResultadoDto, List<FiltroAplicadoDto>)> PrepararExportacion(
        ReportesFiltroViewModel filtro, List<string> orden)
    {
        var resultado = await _reporteService.GenerarAsync(filtro.ToDto());
        AplicarOrden(resultado, orden);
        var opciones = await _reporteService.GetOpcionesFiltroAsync();

        var aplicados = new List<FiltroAplicadoDto>();

        void Agregar(string campo, string? valor)
        {
            if (!string.IsNullOrWhiteSpace(valor))
                aplicados.Add(new FiltroAplicadoDto { Campo = campo, Valor = valor });
        }

        static string? NombresDe(IEnumerable<OpcionDto> opciones, List<int> ids) =>
            ids.Count == 0 ? null : string.Join(", ", opciones.Where(o => ids.Contains(o.Id)).Select(o => o.Nombre));

        Agregar("Grupo de evaluación", NombresDe(opciones.Grupos, filtro.GrupoIds));
        Agregar("Criterio de evaluación", NombresDe(opciones.Criterios, filtro.CriterioIds));
        Agregar("Institución", NombresDe(opciones.Entidades, filtro.EntidadIds));
        Agregar("Responsable", NombresDe(opciones.Responsables, filtro.ResponsableIds));
        Agregar("Estado", NombresDe(opciones.Estados, filtro.EstadoIds));
        Agregar("Prioridad", NombresDe(opciones.Prioridades, filtro.PrioridadIds));
        Agregar("Zona (código postal)", string.Join(", ", filtro.CodigosPostales.Where(c => !string.IsNullOrWhiteSpace(c))));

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

    /// <summary>
    /// El archivo sale ordenado como se ve en pantalla. "orden" trae pares clave:asc|desc
    /// (grupos, crit:Nombre del grupo, responsable, estado, prioridad). Sin dato, rigen los
    /// mismos valores iniciales de la pantalla: grupos, criterios y responsables de mayor a menor.
    /// </summary>
    private static void AplicarOrden(ReporteResultadoDto r, List<string> orden)
    {
        var dir = orden
            .Select(o => (Pos: o.LastIndexOf(':'), Valor: o))
            .Where(x => x.Pos > 0)
            .GroupBy(x => x.Valor[..x.Pos])
            .ToDictionary(g => g.Key, g => g.Last().Valor[(g.Last().Pos + 1)..] == "desc");

        bool? Desc(string clave) => dir.TryGetValue(clave, out var d) ? d : null;

        static List<T> Ordenar<T>(List<T> lista, Func<T, int> clave, bool? desc, bool inicialDesc)
        {
            var baseLista = inicialDesc ? lista.OrderByDescending(clave).ToList() : lista;
            return desc == false ? baseLista.OrderBy(clave).ToList()
                 : desc == true ? baseLista.OrderByDescending(clave).ToList()
                 : baseLista;
        }

        r.PorGrupo = Ordenar(r.PorGrupo, g => g.Casos, Desc("grupos"), true);
        foreach (var g in r.PorGrupo)
            g.Criterios = Ordenar(g.Criterios, c => c.Cantidad, Desc("crit:" + g.Nombre), true);
        r.PorResponsable = Ordenar(r.PorResponsable, c => c.Cantidad, Desc("responsable"), true);
        r.PorEstado = Ordenar(r.PorEstado, c => c.Cantidad, Desc("estado"), false);
        r.PorPrioridad = Ordenar(r.PorPrioridad, c => c.Cantidad, Desc("prioridad"), false);
    }

    private static List<EstadisticaItemViewModel> MapearConteos(List<ConteoDto> conteos, int total) =>
        conteos.Select(c => new EstadisticaItemViewModel
        {
            Nombre = c.Nombre,
            Cantidad = c.Cantidad,
            Porcentaje = total > 0 ? Math.Round((double)c.Cantidad / total * 100, 1) : 0,
            Color = c.Color ?? "primary"
        }).ToList();
}
