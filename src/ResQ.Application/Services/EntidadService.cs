using Microsoft.EntityFrameworkCore;
using ResQ.Application.DTOs;
using ResQ.Application.Interfaces;
using ResQ.Domain.Entities;
using ResQ.Infrastructure.Data;

namespace ResQ.Application.Services;

public class EntidadService : IEntidadService
{
    private readonly ResQDbContext _context;

    public EntidadService(ResQDbContext context)
    {
        _context = context;
    }

    public async Task<(List<EntidadDto> Entidades, int Total)> GetPaginadoAsync(int pagina, int tamanoPagina)
    {
        var query = _context.Entidad.Where(e => !e.EsGenerica);
        var total = await query.CountAsync();

        var entidades = await query
            .OrderBy(e => e.Nombre)
            .Skip((pagina - 1) * tamanoPagina)
            .Take(tamanoPagina)
            .Select(e => MapToDto(e))
            .ToListAsync();

        return (entidades, total);
    }

    public async Task<EntidadDto?> GetByIdAsync(int id)
    {
        var entidad = await _context.Entidad.FindAsync(id);
        return entidad is null ? null : MapToDto(entidad);
    }

    public async Task<EntidadDto> CreateAsync(EntidadDto dto)
    {
        var entidad = new Entidad
        {
            Nombre = dto.Nombre,
            Direccion = dto.Direccion ?? string.Empty,
            Telefono = dto.Telefono ?? string.Empty,
            Mail = dto.Mail ?? string.Empty,
            SitioWeb = string.IsNullOrWhiteSpace(dto.SitioWeb) ? null : dto.SitioWeb.Trim(),
            EsGenerica = false
        };

        _context.Entidad.Add(entidad);
        await _context.SaveChangesAsync();

        return MapToDto(entidad);
    }

    public async Task<bool> UpdateAsync(EntidadDto dto)
    {
        var entidad = await _context.Entidad.FindAsync(dto.Id);
        if (entidad is null) return false;

        entidad.Nombre = dto.Nombre;
        entidad.Direccion = dto.Direccion ?? string.Empty;
        entidad.Telefono = dto.Telefono ?? string.Empty;
        entidad.Mail = dto.Mail ?? string.Empty;
        entidad.SitioWeb = string.IsNullOrWhiteSpace(dto.SitioWeb) ? null : dto.SitioWeb.Trim();

        await _context.SaveChangesAsync();
        return true;
    }

    public async Task<(bool Exito, string? Motivo)> DeleteAsync(int id)
    {
        var entidad = await _context.Entidad.FindAsync(id);
        if (entidad is null) return (true, null);

        // Formulario.EntidadId tiene DeleteBehavior.Restrict: sin esta
        // verificacion, borrar una institucion con casos cargados llega como
        // SqlException sin manejar. Mismo patron que UsuarioService.DeleteAsync.
        var casosAsociados = await _context.Formulario.CountAsync(f => f.EntidadId == id);
        if (casosAsociados > 0)
        {
            return (false, $"No se puede eliminar \"{entidad.Nombre}\": tiene {casosAsociados} " +
                           (casosAsociados == 1 ? "caso asociado." : "casos asociados."));
        }

        _context.Entidad.Remove(entidad);
        await _context.SaveChangesAsync();
        return (true, null);
    }

    private static EntidadDto MapToDto(Entidad e) => new()
    {
        Id = e.Id,
        Nombre = e.Nombre,
        Direccion = e.Direccion,
        Telefono = e.Telefono,
        Mail = e.Mail,
        SitioWeb = e.SitioWeb
    };
}
