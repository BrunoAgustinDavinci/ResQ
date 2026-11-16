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
            PorMes = AgruparPorMes(formularios),
            PorGrupo = await AgruparPorGrupoAsync(formularios, filtro)
        };
    }

    public async Task<OpcionesFiltroDto> GetOpcionesFiltroAsync()
    {
        var opciones = new OpcionesFiltroDto
        {
            Grupos = await _context.Grupo
                .OrderBy(g => g.Id)
                .Select(g => new OpcionDto { Id = g.Id, Nombre = g.Nombre })
                .ToListAsync(),

            Criterios = await _context.Criterio
                .OrderBy(c => c.IdGrupo).ThenBy(c => c.Id)
                .Select(c => new CriterioOpcionDto { Id = c.Id, Nombre = c.Descripcion, IdGrupo = c.IdGrupo })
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
            .Include(f => f.FormularioCriterio).ThenInclude(fc => fc.Criterio)
            .AsQueryable();

        if (filtro.EstadoIds.Count > 0)
            query = query.Where(f => filtro.EstadoIds.Contains(f.IdEstado));

        if (filtro.PrioridadIds.Count > 0)
            query = query.Where(f => filtro.PrioridadIds.Contains(f.IdPrioridad));

        if (filtro.ResponsableIds.Count > 0)
            query = query.Where(f => f.IdUsuarioResponsable != null && filtro.ResponsableIds.Contains(f.IdUsuarioResponsable.Value));

        if (filtro.EntidadIds.Count > 0)
            query = query.Where(f => filtro.EntidadIds.Contains(f.EntidadId));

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

        if (filtro.GrupoIds.Count > 0)
            query = query.Where(f => f.FormularioCriterio.Any(fc => filtro.GrupoIds.Contains(fc.Criterio!.IdGrupo)));

        if (filtro.CriterioIds.Count > 0)
            query = query.Where(f => f.FormularioCriterio.Any(fc => filtro.CriterioIds.Contains(fc.IdCriterio)));

        var resultado = await query.ToListAsync();

        // Zona: unico filtro que no puede ir en SQL (columna encriptada).
        if (filtro.CodigosPostales.Count > 0)
        {
            var buscados = filtro.CodigosPostales.Select(c => c.Trim()).ToHashSet(StringComparer.OrdinalIgnoreCase);
            resultado = resultado
                .Where(f => buscados.Contains(_enc.Decrypt(f.CodigoPostal)?.Trim() ?? ""))
                .ToList();
        }

        return resultado;
    }

    /// <summary>
    /// Casos por grupo de evaluacion y, dentro de cada uno, por criterio. Si se filtro por grupo solo
    /// salen esos grupos; si se filtro por criterio, solo esos criterios (y los grupos que los tienen).
    /// </summary>
    private async Task<List<GrupoConteoDto>> AgruparPorGrupoAsync(List<Formulario> formularios, ReporteFiltroDto filtro)
    {
        var grupos = await _context.Grupo.Include(g => g.Criterios).OrderBy(g => g.Id).ToListAsync();
        var resultado = new List<GrupoConteoDto>();

        foreach (var grupo in grupos)
        {
            if (filtro.GrupoIds.Count > 0 && !filtro.GrupoIds.Contains(grupo.Id)) continue;

            var criterios = grupo.Criterios
                .Where(c => filtro.CriterioIds.Count == 0 || filtro.CriterioIds.Contains(c.Id))
                .OrderBy(c => c.Id)
                .ToList();
            if (criterios.Count == 0) continue;

            var ids = criterios.Select(c => c.Id).ToHashSet();
            resultado.Add(new GrupoConteoDto
            {
                Nombre = grupo.Nombre,
                Casos = formularios.Count(f => f.FormularioCriterio.Any(fc => ids.Contains(fc.IdCriterio))),
                Criterios = criterios.Select(c => new ConteoDto
                {
                    Nombre = c.Descripcion,
                    Cantidad = formularios.Count(f => f.FormularioCriterio.Any(fc => fc.IdCriterio == c.Id))
                }).ToList()
            });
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
