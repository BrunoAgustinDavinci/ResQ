using Microsoft.EntityFrameworkCore;
using ResQ.Application.DTOs;
using ResQ.Application.Interfaces;
using ResQ.Infrastructure.Data;

namespace ResQ.Application.Services;

public class HistorialService : IHistorialService
{
    private readonly ResQDbContext _context;

    public HistorialService(ResQDbContext context)
    {
        _context = context;
    }

    public async Task<List<HistorialDto>> GetPorFormularioAsync(int formularioId)
    {
        var historial = await _context.Historial
            .Include(h => h.Usuario)
            .Include(h => h.HistorialDetalles)
            .Where(h => h.IdFormulario == formularioId)
            .OrderByDescending(h => h.FechaCambio)
            .ToListAsync();

        return historial.Select(h => new HistorialDto
        {
            Id = h.Id,
            FechaCambio = h.FechaCambio,
            Comentario = h.Comentario,
            Autor = h.Usuario is null
                ? "Sistema"
                : $"{h.Usuario.Nombre} {h.Usuario.Apellido}",
            Detalles = h.HistorialDetalles.Select(d => new HistorialDetalleDto
            {
                CampoModificado = d.CampoModificado,
                ValorAnterior = d.ValorAnterior,
                ValorNuevo = d.ValorNuevo
            }).ToList()
        }).ToList();
    }
}
