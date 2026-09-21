using Microsoft.EntityFrameworkCore;
using ResQ.Application.DTOs;
using ResQ.Application.Interfaces;
using ResQ.Domain.Entities;
using ResQ.Infrastructure.Data;

namespace ResQ.Application.Services;

/// <summary>
/// ABM de las tablas maestras. Dos reglas atraviesan todo:
///  - No se borra un maestro que ya esta en uso: se devuelve el motivo en vez
///    de dejar que SQL Server tire una violacion de clave foranea.
///  - El sistema no puede quedar sin estado inicial: sin el, un caso nuevo no
///    tendria con que estado nacer (ver CatalogoService.GetEstadoInicialAsync).
/// </summary>
public class AdministracionService : IAdministracionService
{
    private readonly ResQDbContext _context;

    public AdministracionService(ResQDbContext context)
    {
        _context = context;
    }

    // ------------------------------------------------------------- Estados
    public async Task<List<EstadoMaestroDto>> GetEstadosAsync()
    {
        var usos = await _context.Formulario
            .GroupBy(f => f.IdEstado)
            .Select(g => new { Id = g.Key, Cantidad = g.Count() })
            .ToDictionaryAsync(x => x.Id, x => x.Cantidad);

        return await _context.Estado
            .OrderBy(e => e.Orden).ThenBy(e => e.Id)
            .Select(e => new EstadoMaestroDto
            {
                Id = e.Id,
                Nombre = e.Nombre,
                Orden = e.Orden,
                ColorHex = e.ColorHex,
                ColorBootstrap = e.ColorBootstrap,
                EsInicial = e.EsInicial,
                EsFinal = e.EsFinal,
                CasosAsociados = usos.ContainsKey(e.Id) ? usos[e.Id] : 0
            })
            .ToListAsync();
    }

    public async Task<ResultadoOperacionDto> GuardarEstadoAsync(EstadoMaestroDto dto)
    {
        var error = ValidarNombre(dto.Nombre);
        if (error is not null) return ResultadoOperacionDto.Error(error);

        var estado = dto.Id == 0 ? new Estado() : await _context.Estado.FindAsync(dto.Id);
        if (estado is null) return ResultadoOperacionDto.Error("El estado no existe.");

        // Sacarle la marca de inicial al unico que la tiene dejaria a los casos
        // nuevos sin estado con el que nacer.
        if (!dto.EsInicial && estado.EsInicial &&
            !await _context.Estado.AnyAsync(e => e.Id != estado.Id && e.EsInicial))
            return ResultadoOperacionDto.Error("Tiene que haber un estado inicial: marcá otro antes de sacarle la marca a este.");

        estado.Nombre = dto.Nombre.Trim();
        estado.Orden = dto.Orden;
        estado.ColorHex = string.IsNullOrWhiteSpace(dto.ColorHex) ? "#cbd5e1" : dto.ColorHex.Trim();
        estado.ColorBootstrap = string.IsNullOrWhiteSpace(dto.ColorBootstrap) ? "secondary" : dto.ColorBootstrap.Trim();
        estado.EsInicial = dto.EsInicial;
        estado.EsFinal = dto.EsFinal;

        if (dto.Id == 0) _context.Estado.Add(estado);

        // Un solo estado inicial: marcar uno nuevo le saca la marca al anterior.
        if (estado.EsInicial)
        {
            await _context.SaveChangesAsync();
            foreach (var otro in await _context.Estado.Where(e => e.Id != estado.Id && e.EsInicial).ToListAsync())
                otro.EsInicial = false;
        }

        await _context.SaveChangesAsync();
        return ResultadoOperacionDto.Ok();
    }

    public async Task<ResultadoOperacionDto> EliminarEstadoAsync(int id)
    {
        var estado = await _context.Estado.FindAsync(id);
        if (estado is null) return ResultadoOperacionDto.Ok();

        var casos = await _context.Formulario.CountAsync(f => f.IdEstado == id);
        if (casos > 0)
            return ResultadoOperacionDto.Error($"No se puede eliminar \"{estado.Nombre}\": tiene {casos} caso(s) en ese estado.");

        if (estado.EsInicial && !await _context.Estado.AnyAsync(e => e.Id != id && e.EsInicial))
            return ResultadoOperacionDto.Error("Es el único estado inicial: marcá otro antes de eliminarlo.");

        _context.Estado.Remove(estado);
        await _context.SaveChangesAsync();
        return ResultadoOperacionDto.Ok();
    }

    // --------------------------------------------------------- Prioridades
    public async Task<List<PrioridadMaestroDto>> GetPrioridadesAsync()
    {
        var usos = await _context.Formulario
            .GroupBy(f => f.IdPrioridad)
            .Select(g => new { Id = g.Key, Cantidad = g.Count() })
            .ToDictionaryAsync(x => x.Id, x => x.Cantidad);

        return await _context.Prioridad
            .OrderBy(p => p.Orden).ThenBy(p => p.Id)
            .Select(p => new PrioridadMaestroDto
            {
                Id = p.Id,
                Nombre = p.Nombre,
                Descripcion = p.Descripcion,
                Orden = p.Orden,
                ColorBootstrap = p.ColorBootstrap,
                EsCritica = p.EsCritica,
                CasosAsociados = usos.ContainsKey(p.Id) ? usos[p.Id] : 0
            })
            .ToListAsync();
    }

    public async Task<ResultadoOperacionDto> GuardarPrioridadAsync(PrioridadMaestroDto dto)
    {
        var error = ValidarNombre(dto.Nombre);
        if (error is not null) return ResultadoOperacionDto.Error(error);

        var prioridad = dto.Id == 0 ? new Prioridad() : await _context.Prioridad.FindAsync(dto.Id);
        if (prioridad is null) return ResultadoOperacionDto.Error("La prioridad no existe.");

        prioridad.Nombre = dto.Nombre.Trim();
        prioridad.Descripcion = dto.Descripcion?.Trim() ?? string.Empty;
        prioridad.Orden = dto.Orden;
        prioridad.ColorBootstrap = string.IsNullOrWhiteSpace(dto.ColorBootstrap) ? "secondary" : dto.ColorBootstrap.Trim();
        prioridad.EsCritica = dto.EsCritica;

        if (dto.Id == 0) _context.Prioridad.Add(prioridad);
        await _context.SaveChangesAsync();
        return ResultadoOperacionDto.Ok();
    }

    public async Task<ResultadoOperacionDto> EliminarPrioridadAsync(int id)
    {
        var prioridad = await _context.Prioridad.FindAsync(id);
        if (prioridad is null) return ResultadoOperacionDto.Ok();

        var casos = await _context.Formulario.CountAsync(f => f.IdPrioridad == id);
        if (casos > 0)
            return ResultadoOperacionDto.Error($"No se puede eliminar \"{prioridad.Nombre}\": tiene {casos} caso(s) asociado(s).");

        _context.Prioridad.Remove(prioridad);
        await _context.SaveChangesAsync();
        return ResultadoOperacionDto.Ok();
    }

    // -------------------------------------------------------------- Grupos
    public async Task<List<GrupoMaestroDto>> GetGruposAsync() =>
        await _context.Grupo
            .OrderBy(g => g.Nombre)
            .Select(g => new GrupoMaestroDto
            {
                Id = g.Id,
                Nombre = g.Nombre,
                CriteriosAsociados = g.Criterios.Count
            })
            .ToListAsync();

    public async Task<ResultadoOperacionDto> GuardarGrupoAsync(GrupoMaestroDto dto)
    {
        var error = ValidarNombre(dto.Nombre);
        if (error is not null) return ResultadoOperacionDto.Error(error);

        var grupo = dto.Id == 0 ? new Grupo() : await _context.Grupo.FindAsync(dto.Id);
        if (grupo is null) return ResultadoOperacionDto.Error("El grupo no existe.");

        grupo.Nombre = dto.Nombre.Trim();
        if (dto.Id == 0) _context.Grupo.Add(grupo);
        await _context.SaveChangesAsync();
        return ResultadoOperacionDto.Ok();
    }

    public async Task<ResultadoOperacionDto> EliminarGrupoAsync(int id)
    {
        var grupo = await _context.Grupo.FindAsync(id);
        if (grupo is null) return ResultadoOperacionDto.Ok();

        var criterios = await _context.Criterio.CountAsync(c => c.IdGrupo == id);
        if (criterios > 0)
            return ResultadoOperacionDto.Error($"No se puede eliminar \"{grupo.Nombre}\": tiene {criterios} criterio(s).");

        _context.Grupo.Remove(grupo);
        await _context.SaveChangesAsync();
        return ResultadoOperacionDto.Ok();
    }

    // ----------------------------------------------------------- Criterios
    public async Task<List<CriterioMaestroDto>> GetCriteriosAsync()
    {
        var usos = await _context.FormularioCriterio
            .GroupBy(fc => fc.IdCriterio)
            .Select(g => new { Id = g.Key, Cantidad = g.Count() })
            .ToDictionaryAsync(x => x.Id, x => x.Cantidad);

        return await _context.Criterio
            .Include(c => c.Grupo)
            .OrderBy(c => c.IdGrupo).ThenBy(c => c.Descripcion)
            .Select(c => new CriterioMaestroDto
            {
                Id = c.Id,
                IdGrupo = c.IdGrupo,
                NombreGrupo = c.Grupo != null ? c.Grupo.Nombre : string.Empty,
                Descripcion = c.Descripcion,
                CasosAsociados = usos.ContainsKey(c.Id) ? usos[c.Id] : 0
            })
            .ToListAsync();
    }

    public async Task<ResultadoOperacionDto> GuardarCriterioAsync(CriterioMaestroDto dto)
    {
        var error = ValidarNombre(dto.Descripcion);
        if (error is not null) return ResultadoOperacionDto.Error(error);

        if (!await _context.Grupo.AnyAsync(g => g.Id == dto.IdGrupo))
            return ResultadoOperacionDto.Error("Elegí un grupo de evaluación.");

        var criterio = dto.Id == 0 ? new Criterio() : await _context.Criterio.FindAsync(dto.Id);
        if (criterio is null) return ResultadoOperacionDto.Error("El criterio no existe.");

        criterio.Descripcion = dto.Descripcion.Trim();
        criterio.IdGrupo = dto.IdGrupo;
        if (dto.Id == 0) _context.Criterio.Add(criterio);
        await _context.SaveChangesAsync();
        return ResultadoOperacionDto.Ok();
    }

    public async Task<ResultadoOperacionDto> EliminarCriterioAsync(int id)
    {
        var criterio = await _context.Criterio.FindAsync(id);
        if (criterio is null) return ResultadoOperacionDto.Ok();

        var casos = await _context.FormularioCriterio.CountAsync(fc => fc.IdCriterio == id);
        if (casos > 0)
            return ResultadoOperacionDto.Error($"No se puede eliminar: {casos} caso(s) tienen marcado este criterio.");

        _context.Criterio.Remove(criterio);
        await _context.SaveChangesAsync();
        return ResultadoOperacionDto.Ok();
    }

    // --------------------------------------------------------------- Roles
    public async Task<List<RolMaestroDto>> GetRolesAsync() =>
        await _context.Rol
            .OrderBy(r => r.Id)
            .Select(r => new RolMaestroDto
            {
                Id = r.Id,
                Nombre = r.Nombre,
                UsuariosAsociados = r.Usuarios.Count
            })
            .ToListAsync();

    public async Task<ResultadoOperacionDto> GuardarRolAsync(RolMaestroDto dto)
    {
        var error = ValidarNombre(dto.Nombre);
        if (error is not null) return ResultadoOperacionDto.Error(error);

        var rol = dto.Id == 0 ? new Rol() : await _context.Rol.FindAsync(dto.Id);
        if (rol is null) return ResultadoOperacionDto.Error("El rol no existe.");

        rol.Nombre = dto.Nombre.Trim();
        if (dto.Id == 0) _context.Rol.Add(rol);
        await _context.SaveChangesAsync();
        return ResultadoOperacionDto.Ok();
    }

    public async Task<ResultadoOperacionDto> EliminarRolAsync(int id)
    {
        var rol = await _context.Rol.FindAsync(id);
        if (rol is null) return ResultadoOperacionDto.Ok();

        var usuarios = await _context.Usuario.CountAsync(u => u.IdRol == id);
        if (usuarios > 0)
            return ResultadoOperacionDto.Error($"No se puede eliminar \"{rol.Nombre}\": lo usan {usuarios} usuario(s).");

        _context.Rol.Remove(rol);
        await _context.SaveChangesAsync();
        return ResultadoOperacionDto.Ok();
    }

    private static string? ValidarNombre(string? nombre) =>
        string.IsNullOrWhiteSpace(nombre) ? "El nombre es obligatorio." : null;
}
