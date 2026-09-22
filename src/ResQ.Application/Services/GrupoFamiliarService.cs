using Microsoft.EntityFrameworkCore;
using ResQ.Application.DTOs;
using ResQ.Application.Interfaces;
using ResQ.Domain.Entities;
using ResQ.Infrastructure.Data;

namespace ResQ.Application.Services;

public class GrupoFamiliarService : IGrupoFamiliarService
{
    private readonly ResQDbContext _context;
    private readonly EncryptionService _enc;
    private readonly IHistorialService _historialService;

    public GrupoFamiliarService(ResQDbContext context, EncryptionService enc, IHistorialService historialService)
    {
        _context = context;
        _enc = enc;
        _historialService = historialService;
    }

    public async Task<List<CasoRelacionadoDto>> GetHermanosAsync(int formularioId)
    {
        var formulario = await _context.Formulario.FindAsync(formularioId);
        if (formulario?.IdGrupoFamiliar is not int grupoId) return new List<CasoRelacionadoDto>();

        var hermanos = await _context.Formulario
            .Where(f => f.IdGrupoFamiliar == grupoId && f.Id != formularioId)
            .OrderBy(f => f.Id)
            .ToListAsync();

        // Sin Include(Estado): con el proveedor InMemory, un Include sobre una FK
        // requerida sin fila relacionada descarta la fila entera (ver el mismo
        // gotcha documentado en FormularioServiceTests). Un diccionario aparte lo evita.
        var estados = await _context.Estado.ToDictionaryAsync(e => e.Id, e => e.Nombre);

        return hermanos.Select(f => new CasoRelacionadoDto
        {
            Id = f.Id,
            NombreMenor = _enc.Decrypt(f.NombreMenor) ?? string.Empty,
            NombreEstado = estados.GetValueOrDefault(f.IdEstado)
        }).ToList();
    }

    public async Task<ResultadoOperacionDto> VincularAsync(int formularioId, int otroFormularioId, int usuarioActualId)
    {
        if (formularioId == otroFormularioId)
            return ResultadoOperacionDto.Error("Un caso no puede vincularse consigo mismo.");

        var uno = await _context.Formulario.FindAsync(formularioId);
        var otro = await _context.Formulario.FindAsync(otroFormularioId);
        if (uno is null || otro is null)
            return ResultadoOperacionDto.Error("Alguno de los dos casos no existe.");

        if (uno.IdGrupoFamiliar is not null && uno.IdGrupoFamiliar == otro.IdGrupoFamiliar)
            return ResultadoOperacionDto.Ok();   // ya son hermanos, nada que hacer

        if (uno.IdGrupoFamiliar is not null && otro.IdGrupoFamiliar is not null)
            return ResultadoOperacionDto.Error(
                "Los dos casos ya pertenecen a grupos familiares distintos. Desvinculá alguno primero.");

        int grupoId;
        if (uno.IdGrupoFamiliar is int idUno)
        {
            grupoId = idUno;
        }
        else if (otro.IdGrupoFamiliar is int idOtro)
        {
            grupoId = idOtro;
        }
        else
        {
            var grupo = new GrupoFamiliar();
            _context.GrupoFamiliar.Add(grupo);
            await _context.SaveChangesAsync();
            grupoId = grupo.Id;
        }

        uno.IdGrupoFamiliar = grupoId;
        otro.IdGrupoFamiliar = grupoId;
        await _context.SaveChangesAsync();

        await _historialService.RegistrarAsync(uno.Id, usuarioActualId,
            $"Vinculado como caso familiar con #SIT-{otro.Id:D3}");
        await _historialService.RegistrarAsync(otro.Id, usuarioActualId,
            $"Vinculado como caso familiar con #SIT-{uno.Id:D3}");

        return ResultadoOperacionDto.Ok();
    }

    public async Task<ResultadoOperacionDto> DesvincularAsync(int formularioId, int usuarioActualId)
    {
        var formulario = await _context.Formulario.FindAsync(formularioId);
        if (formulario?.IdGrupoFamiliar is not int grupoId)
            return ResultadoOperacionDto.Error("El caso no tiene grupo familiar.");

        formulario.IdGrupoFamiliar = null;

        // Se excluye por Id, no por IdGrupoFamiliar == grupoId: el cambio de
        // arriba todavia no esta guardado, y una consulta LINQ contra el
        // proveedor InMemory no ve los cambios pendientes hasta SaveChanges.
        var restantes = await _context.Formulario
            .Where(f => f.IdGrupoFamiliar == grupoId && f.Id != formularioId)
            .ToListAsync();

        // Un grupo de una sola persona no tiene sentido: se disuelve.
        if (restantes.Count <= 1)
        {
            foreach (var f in restantes) f.IdGrupoFamiliar = null;

            var grupo = await _context.GrupoFamiliar.FindAsync(grupoId);
            if (grupo is not null) _context.GrupoFamiliar.Remove(grupo);
        }

        await _context.SaveChangesAsync();

        await _historialService.RegistrarAsync(formulario.Id, usuarioActualId, "Desvinculado del grupo familiar");

        return ResultadoOperacionDto.Ok();
    }
}
