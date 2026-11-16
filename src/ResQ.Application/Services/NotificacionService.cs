using Microsoft.EntityFrameworkCore;
using ResQ.Application.DTOs;
using ResQ.Application.Interfaces;
using ResQ.Domain.Entities;
using ResQ.Infrastructure.Data;

namespace ResQ.Application.Services;

public class NotificacionService : INotificacionService
{
    // Tipos de aviso. Sirven para el icono de la campanita y para poder filtrar
    // mas adelante si se agregan preferencias por evento.
    public const string TipoAsignacion = "Asignacion";
    public const string TipoEstado = "Estado";
    public const string TipoComentario = "Comentario";
    public const string TipoTurno = "Turno";
    public const string TipoCasoExterno = "CasoExterno";

    private readonly ResQDbContext _context;

    public NotificacionService(ResQDbContext context)
    {
        _context = context;
    }

    public async Task NotificarAsync(int destinatarioId, int? actorId, string tipo, string texto, string? link = null)
    {
        // Nadie necesita que le avisen lo que acaba de hacer.
        if (actorId is not null && actorId == destinatarioId) return;

        var destinatario = await _context.Usuario.FindAsync(destinatarioId);
        if (destinatario is null) return;

        _context.Notificacion.Add(new Notificacion
        {
            IdUsuario = destinatarioId,
            IdActor = actorId,
            Tipo = tipo,
            Texto = texto,
            Link = link,
            Fecha = DateTime.Now,
            MostrarEnApp = destinatario.NotificarEnApp,
            // El mail no se manda aca: la fila queda como pendiente y la envia el
            // servicio en segundo plano, con reintento si el SMTP esta caido.
            RequiereMail = destinatario.NotificarPorMail
        });

        await _context.SaveChangesAsync();
    }

    public async Task<List<NotificacionDto>> GetUltimasAsync(int usuarioId, int cantidad = 10) =>
        await _context.Notificacion
            .Where(n => n.IdUsuario == usuarioId && n.MostrarEnApp && !n.Leida)
            .OrderByDescending(n => n.Fecha).ThenByDescending(n => n.Id)
            .Take(cantidad)
            .Select(n => new NotificacionDto
            {
                Id = n.Id,
                Tipo = n.Tipo,
                Texto = n.Texto,
                Link = n.Link,
                Fecha = n.Fecha,
                Leida = n.Leida
            })
            .ToListAsync();

    public async Task<int> ContarNoLeidasAsync(int usuarioId, string? excluirTipo = null) =>
        await _context.Notificacion.CountAsync(n => n.IdUsuario == usuarioId && n.MostrarEnApp && !n.Leida && n.Tipo != excluirTipo);

    public async Task MarcarLeidaAsync(int notificacionId, int usuarioId)
    {
        // El id del usuario va en el filtro, no solo en la consulta previa: sin eso
        // cualquiera podria marcar como leidas las notificaciones de otro.
        var notificacion = await _context.Notificacion
            .FirstOrDefaultAsync(n => n.Id == notificacionId && n.IdUsuario == usuarioId);

        if (notificacion is null || notificacion.Leida) return;

        notificacion.Leida = true;
        await _context.SaveChangesAsync();
    }

    public async Task MarcarTodasLeidasAsync(int usuarioId)
    {
        var pendientes = await _context.Notificacion
            .Where(n => n.IdUsuario == usuarioId && !n.Leida)
            .ToListAsync();

        if (pendientes.Count == 0) return;

        foreach (var notificacion in pendientes) notificacion.Leida = true;
        await _context.SaveChangesAsync();
    }

    public async Task<PreferenciasNotificacionDto> GetPreferenciasAsync(int usuarioId)
    {
        var usuario = await _context.Usuario.FindAsync(usuarioId);
        return new PreferenciasNotificacionDto
        {
            PorMail = usuario?.NotificarPorMail ?? true,
            EnApp = usuario?.NotificarEnApp ?? true
        };
    }

    public async Task<ResultadoOperacionDto> GuardarPreferenciasAsync(int usuarioId, PreferenciasNotificacionDto preferencias)
    {
        if (!preferencias.PorMail && !preferencias.EnApp)
            return ResultadoOperacionDto.Error("Debe quedar activo al menos un medio de aviso: mail o la aplicación.");

        var usuario = await _context.Usuario.FindAsync(usuarioId);
        if (usuario is null) return ResultadoOperacionDto.Error("No se encontró el usuario.");

        usuario.NotificarPorMail = preferencias.PorMail;
        usuario.NotificarEnApp = preferencias.EnApp;
        await _context.SaveChangesAsync();
        return ResultadoOperacionDto.Ok();
    }

    public async Task<List<(int Id, string Mail, string Nombre, string Texto)>> GetMailsPendientesAsync(int maximo = 50)
    {
        var pendientes = await _context.Notificacion
            .Include(n => n.Usuario)
            .Where(n => n.RequiereMail && n.MailEnviado == null)
            .OrderBy(n => n.Fecha)
            .Take(maximo)
            .ToListAsync();

        return pendientes
            .Where(n => n.Usuario is not null)
            .Select(n => (n.Id, n.Usuario!.Mail, $"{n.Usuario.Nombre} {n.Usuario.Apellido}", n.Texto))
            .ToList();
    }

    public async Task MarcarMailEnviadoAsync(int notificacionId)
    {
        var notificacion = await _context.Notificacion.FindAsync(notificacionId);
        if (notificacion is null) return;

        notificacion.MailEnviado = DateTime.Now;
        await _context.SaveChangesAsync();
    }
}
