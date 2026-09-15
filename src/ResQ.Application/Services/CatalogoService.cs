using Microsoft.EntityFrameworkCore;
using ResQ.Application.DTOs;
using ResQ.Application.Interfaces;
using ResQ.Infrastructure.Data;

namespace ResQ.Application.Services;

public class CatalogoService : ICatalogoService
{
    private readonly ResQDbContext _context;

    /// <summary>
    /// Nombre del estado inicial. Sigue siendo una constante y no una columna
    /// de la tabla: convertirlo en configurable es parte de DT-05 en el plan de
    /// seguimiento, que implica cambio de esquema.
    /// </summary>
    private const string NombreEstadoInicial = "Sin Asignación";

    public CatalogoService(ResQDbContext context)
    {
        _context = context;
    }

    public async Task<List<OpcionDto>> GetEstadosAsync() =>
        await _context.Estado
            .Select(e => new OpcionDto { Id = e.Id, Nombre = e.Nombre })
            .ToListAsync();

    public async Task<List<OpcionDto>> GetPrioridadesAsync() =>
        await _context.Prioridad
            .Select(p => new OpcionDto { Id = p.Id, Nombre = p.Nombre })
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
        var estado = await _context.Estado
            .FirstOrDefaultAsync(e => e.Nombre == NombreEstadoInicial);

        return estado is null ? null : new OpcionDto { Id = estado.Id, Nombre = estado.Nombre };
    }
}
