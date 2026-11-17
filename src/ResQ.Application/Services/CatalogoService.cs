using Microsoft.EntityFrameworkCore;
using ResQ.Application.DTOs;
using ResQ.Application.Interfaces;
using ResQ.Infrastructure.Data;

namespace ResQ.Application.Services;

public class CatalogoService : ICatalogoService
{
    private readonly ResQDbContext _context;

    public CatalogoService(ResQDbContext context)
    {
        _context = context;
    }

    public async Task<List<EstadoDto>> GetEstadosAsync() =>
        await _context.Estado
            .OrderBy(e => e.Orden).ThenBy(e => e.Id)
            .Select(e => new EstadoDto
            {
                Id = e.Id,
                Nombre = e.Nombre,
                Orden = e.Orden,
                ColorHex = e.ColorHex,
                ColorBootstrap = e.ColorBootstrap,
                EsInicial = e.EsInicial,
                EsFinal = e.EsFinal,
                EsArchivo = e.EsArchivo,
                DiasParaAutoTransicion = e.DiasParaAutoTransicion,
                IdEstadoDestinoAutoTransicion = e.IdEstadoDestinoAutoTransicion
            })
            .ToListAsync();

    public async Task<List<PrioridadDto>> GetPrioridadesAsync() =>
        await _context.Prioridad
            .OrderBy(p => p.Orden).ThenBy(p => p.Id)
            .Select(p => new PrioridadDto
            {
                Id = p.Id,
                Nombre = p.Nombre,
                Orden = p.Orden,
                ColorBootstrap = p.ColorBootstrap,
                EsCritica = p.EsCritica
            })
            .ToListAsync();

    public async Task<List<OpcionDto>> GetEntidadesAsync(bool soloNoGenericas = true)
    {
        var query = _context.Entidad.AsQueryable();
        if (soloNoGenericas) query = query.Where(e => !e.EsGenerica);

        return await query
            .OrderBy(e => e.Nombre)
            .Select(e => new OpcionDto { Id = e.Id, Nombre = e.Nombre })
            .ToListAsync();
    }

    public async Task<List<OpcionDto>> GetUsuariosAsync() =>
        await _context.Usuario
            .Where(u => u.Activo)
            .OrderBy(u => u.Apellido).ThenBy(u => u.Nombre)
            .Select(u => new OpcionDto { Id = u.Id, Nombre = u.Nombre + " " + u.Apellido })
            .ToListAsync();

    public async Task<List<GrupoConCriteriosDto>> GetGruposConCriteriosAsync() =>
        await _context.Grupo
            .Include(g => g.Criterios)
            .Select(g => new GrupoConCriteriosDto
            {
                Id = g.Id,
                Nombre = g.Nombre,
                Criterios = g.Criterios
                    .Select(c => new OpcionDto { Id = c.Id, Nombre = c.Descripcion })
                    .ToList()
            })
            .ToListAsync();

    public async Task<OpcionDto?> GetEstadoInicialAsync()
    {
        // Antes se buscaba por el nombre "Sin Asignación": renombrar el estado
        // desde la base dejaba al sistema sin poder dar de alta casos.
        var estado = await _context.Estado
            .Where(e => e.EsInicial)
            .OrderBy(e => e.Orden)
            .FirstOrDefaultAsync();

        return estado is null ? null : new OpcionDto { Id = estado.Id, Nombre = estado.Nombre };
    }
}
