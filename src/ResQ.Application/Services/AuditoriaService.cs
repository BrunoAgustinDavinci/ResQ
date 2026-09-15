using ResQ.Application.Interfaces;
using ResQ.Domain.Entities;
using ResQ.Infrastructure.Data;

namespace ResQ.Application.Services;

public class AuditoriaService : IAuditoriaService
{
    private readonly ResQDbContext _context;

    public AuditoriaService(ResQDbContext context)
    {
        _context = context;
    }

    public async Task RegistrarAsync(int usuarioId, string accion, string tablaAfectada, string? detalle = null)
    {
        _context.LogSistema.Add(new LogSistema
        {
            IdUsuario = usuarioId,
            Accion = accion,
            TablaAfectada = tablaAfectada,
            Fecha = DateTime.Now,
            Detalle = detalle
        });

        await _context.SaveChangesAsync();
    }
}
