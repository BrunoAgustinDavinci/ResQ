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

        // Algunas operaciones guardan ids (estado, prioridad, responsable, entidad);
        // se traducen a nombre al leer para que el historial sea legible, sin
        // tocar lo ya guardado. Si el valor no es un id conocido se muestra tal cual.
        var estados = await _context.Estado.ToDictionaryAsync(e => e.Id.ToString(), e => e.Nombre);
        var prioridades = await _context.Prioridad.ToDictionaryAsync(p => p.Id.ToString(), p => p.Nombre);
        var entidades = await _context.Entidad.ToDictionaryAsync(e => e.Id.ToString(), e => e.Nombre);
        var usuarios = await _context.Usuario.ToDictionaryAsync(u => u.Id.ToString(), u => $"{u.Nombre} {u.Apellido}");

        var traducciones = new Dictionary<string, (string Etiqueta, Dictionary<string, string>? Nombres)>
        {
            ["IdEstado"] = ("Estado", estados),
            ["IdPrioridad"] = ("Prioridad", prioridades),
            ["EntidadId"] = ("Entidad", entidades),
            ["IdUsuarioResponsable"] = ("Responsable", usuarios),
            ["FechaNacimiento"] = ("Fecha de nacimiento", null),
            ["NombreMenor"] = ("Nombre del menor", null),
            ["CodigoPostal"] = ("CP", null),
            ["Altura"] = ("Número", null),
            ["MesaArticulacion"] = ("Mesa de articulación", null),
            ["NombreSolicitante"] = ("Nombre del solicitante", null),
            ["MailSolicitante"] = ("Email del solicitante", null),
            ["TelefonoSolicitante"] = ("Teléfono del solicitante", null),
        };

        HistorialDetalleDto Traducir(Domain.Entities.HistorialDetalle d)
        {
            if (!traducciones.TryGetValue(d.CampoModificado, out var t))
                return new HistorialDetalleDto { CampoModificado = d.CampoModificado, ValorAnterior = d.ValorAnterior, ValorNuevo = d.ValorNuevo };

            string? Nombre(string? valor) =>
                valor is not null && t.Nombres is not null && t.Nombres.TryGetValue(valor, out var nombre) ? nombre : valor;

            return new HistorialDetalleDto
            {
                CampoModificado = t.Etiqueta,
                ValorAnterior = Nombre(d.ValorAnterior),
                ValorNuevo = Nombre(d.ValorNuevo)
            };
        }

        return historial.Select(h => new HistorialDto
        {
            Id = h.Id,
            FechaCambio = h.FechaCambio,
            Comentario = h.Comentario,
            Autor = h.Usuario is null
                ? "Sistema"
                : $"{h.Usuario.Nombre} {h.Usuario.Apellido}",
            Detalles = h.HistorialDetalles.OrderBy(d => d.Id).Select(Traducir).ToList()
        }).ToList();
    }

    public async Task RegistrarAsync(int formularioId, int usuarioId, string comentario,
        string? campo = null, string? valorAnterior = null, string? valorNuevo = null)
    {
        var historial = new Domain.Entities.Historial
        {
            IdFormulario = formularioId,
            IdUsuario = usuarioId,
            FechaCambio = DateTime.Now,
            Comentario = comentario
        };
        _context.Historial.Add(historial);
        await _context.SaveChangesAsync();

        if (campo is null) return;

        _context.HistorialDetalle.Add(new Domain.Entities.HistorialDetalle
        {
            IdHistorial = historial.Id,
            CampoModificado = campo,
            ValorAnterior = valorAnterior,
            ValorNuevo = valorNuevo
        });
        await _context.SaveChangesAsync();
    }
}
