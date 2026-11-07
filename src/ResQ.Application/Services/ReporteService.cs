using Microsoft.EntityFrameworkCore;
using ResQ.Application.DTOs;
using ResQ.Application.Interfaces;
using ResQ.Domain.Entities;
using ResQ.Infrastructure.Data;

namespace ResQ.Application.Services;

/// <summary>
/// Agrega estadisticas de formularios para la pantalla de Reportes, aplicando
/// los filtros recibidos.
///
/// Reparto de responsabilidades entre SQL y memoria: todos los filtros se
/// traducen a SQL menos el de zona (CodigoPostal), porque esa columna esta
/// encriptada con AES en la capa de aplicacion y SQL Server no puede
/// compararla. Ese se aplica despues de materializar, desencriptando cada
/// valor. Ver CRIT-02 en PLAN-DE-SEGUIMIENTO.txt.
///
/// Las metricas (criticos, terminados, en curso) y los colores salen de los
/// atributos de Estado y Prioridad en la base, no de sus nombres: renombrar un
/// estado ya no altera los numeros ni los colores del reporte.
/// </summary>
public class ReporteService : IReporteService
{
    private readonly ResQDbContext _context;
    private readonly EncryptionService _enc;

    private const string SinAsignar = "Sin asignar";
    private const string SinEstado = "Sin estado";
    private const string SinPrioridad = "Sin prioridad";

    public ReporteService(ResQDbContext context, EncryptionService enc)
    {
        _context = context;
        _enc = enc;
    }

    public async Task<ReporteResultadoDto> GenerarAsync(ReporteFiltroDto filtro)
    {
        var formularios = await AplicarFiltrosAsync(filtro);

        // Todos los estados de la base, no solo los que tienen casos: una tarjeta
        // en cero también informa ("no hay demorados").
        var estados = await _context.Estado
            .OrderBy(e => e.Orden).ThenBy(e => e.Id)
            .ToListAsync();

        return new ReporteResultadoDto
        {
            TotalCasos = formularios.Count,
            CasosCriticos = formularios.Count(f => f.Prioridad?.EsCritica == true),
            CasosPorEstado = estados
                .Select(e => new ConteoDto
                {
                    Nombre = e.Nombre,
                    Cantidad = formularios.Count(f => f.IdEstado == e.Id),
                    Color = e.ColorBootstrap
                })
                .ToList(),

            PorEstado = Agrupar(formularios,
                f => f.Estado?.Nombre ?? SinEstado,
                f => f.Estado?.ColorBootstrap),
            PorPrioridad = Agrupar(formularios,
                f => f.Prioridad?.Nombre ?? SinPrioridad,
                f => f.Prioridad?.ColorBootstrap),
            PorResponsable = Agrupar(formularios,
                f => f.UsuarioResponsable != null
                    ? $"{f.UsuarioResponsable.Nombre} {f.UsuarioResponsable.Apellido}"
                    : SinAsignar,
                _ => null),
            PorMes = AgruparPorMes(formularios)
        };
    }

    public async Task<OpcionesFiltroDto> GetOpcionesFiltroAsync()
    {
        var opciones = new OpcionesFiltroDto
        {
            Criterios = await _context.Criterio
                .OrderBy(c => c.Descripcion)
                .Select(c => new OpcionDto { Id = c.Id, Nombre = c.Descripcion })
                .ToListAsync(),

            Entidades = await _context.Entidad
                .OrderBy(e => e.Nombre)
                .Select(e => new OpcionDto { Id = e.Id, Nombre = e.Nombre })
                .ToListAsync(),

            Responsables = await _context.Usuario
                .Where(u => u.Activo)
                .OrderBy(u => u.Apellido)
                .Select(u => new OpcionDto { Id = u.Id, Nombre = u.Nombre + " " + u.Apellido })
                .ToListAsync(),

            Estados = await _context.Estado
                .OrderBy(e => e.Orden).ThenBy(e => e.Id)
                .Select(e => new OpcionDto { Id = e.Id, Nombre = e.Nombre })
                .ToListAsync(),

            Prioridades = await _context.Prioridad
                .OrderBy(p => p.Orden).ThenBy(p => p.Id)
                .Select(p => new OpcionDto { Id = p.Id, Nombre = p.Nombre })
                .ToListAsync()
        };

        // Las zonas salen de desencriptar los codigos postales cargados. No se
        // puede hacer un SELECT DISTINCT en SQL sobre una columna encriptada:
        // dos filas con el mismo codigo tienen ciphertext distinto (IV aleatorio).
        var codigosCrudos = await _context.Formulario
            .Select(f => f.CodigoPostal)
            .ToListAsync();

        opciones.Zonas = codigosCrudos
            .Select(c => _enc.Decrypt(c))
            .Where(c => !string.IsNullOrWhiteSpace(c))
            .Select(c => c.Trim())
            .Distinct()
            .OrderBy(c => c)
            .ToList();

        return opciones;
    }

    private async Task<List<Formulario>> AplicarFiltrosAsync(ReporteFiltroDto filtro)
    {
        var query = _context.Formulario
            .Include(f => f.Estado)
            .Include(f => f.Prioridad)
            .Include(f => f.UsuarioResponsable)
            .AsQueryable();

        if (filtro.EstadoId.HasValue)
            query = query.Where(f => f.IdEstado == filtro.EstadoId.Value);

        if (filtro.PrioridadId.HasValue)
            query = query.Where(f => f.IdPrioridad == filtro.PrioridadId.Value);

        if (filtro.ResponsableId.HasValue)
            query = query.Where(f => f.IdUsuarioResponsable == filtro.ResponsableId.Value);

        if (filtro.EntidadId.HasValue)
            query = query.Where(f => f.EntidadId == filtro.EntidadId.Value);

        if (filtro.EdadMin.HasValue)
            query = query.Where(f => f.Edad != null && f.Edad >= filtro.EdadMin.Value);

        if (filtro.EdadMax.HasValue)
            query = query.Where(f => f.Edad != null && f.Edad <= filtro.EdadMax.Value);

        if (filtro.FechaDesde.HasValue)
            query = query.Where(f => f.FechaCarga >= filtro.FechaDesde.Value);

        if (filtro.FechaHasta.HasValue)
        {
            // Se toma el dia completo: si el usuario elige "hasta el 15", espera
            // que entren los casos cargados ese mismo 15 a cualquier hora.
            var hasta = filtro.FechaHasta.Value.Date.AddDays(1);
            query = query.Where(f => f.FechaCarga < hasta);
        }

        if (filtro.CriterioId.HasValue)
        {
            query = query.Where(f => f.FormularioCriterio
                .Any(fc => fc.IdCriterio == filtro.CriterioId.Value));
        }

        var resultado = await query.ToListAsync();

        // Zona: unico filtro que no puede ir en SQL (columna encriptada).
        if (!string.IsNullOrWhiteSpace(filtro.CodigoPostal))
        {
            var buscado = filtro.CodigoPostal.Trim();
            resultado = resultado
                .Where(f => string.Equals(_enc.Decrypt(f.CodigoPostal)?.Trim(), buscado,
                                          StringComparison.OrdinalIgnoreCase))
                .ToList();
        }

        return resultado;
    }

    private static List<ConteoDto> Agrupar(
        List<Formulario> formularios, Func<Formulario, string> clave, Func<Formulario, string?> color) =>
        formularios
            .GroupBy(clave)
            .Select(g => new ConteoDto
            {
                Nombre = g.Key,
                Cantidad = g.Count(),
                Color = color(g.First())
            })
            .OrderByDescending(x => x.Cantidad)
            .ToList();

    private static List<ConteoMesDto> AgruparPorMes(List<Formulario> formularios)
    {
        var desde = DateTime.Now.AddMonths(-5);
        var primerMes = new DateTime(desde.Year, desde.Month, 1);

        return formularios
            .Where(f => f.FechaCarga >= primerMes)
            .GroupBy(f => new { f.FechaCarga.Year, f.FechaCarga.Month })
            .Select(g => new ConteoMesDto
            {
                Anio = g.Key.Year,
                Mes = g.Key.Month,
                Cantidad = g.Count()
            })
            .OrderBy(x => x.Anio).ThenBy(x => x.Mes)
            .ToList();
    }
}
