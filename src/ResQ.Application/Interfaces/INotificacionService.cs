using ResQ.Application.DTOs;

namespace ResQ.Application.Interfaces;

public interface INotificacionService
{
    /// <summary>
    /// Deja el aviso para el destinatario. No hace nada si el destinatario es
    /// quien hizo la accion: a nadie le sirve que le avisen lo que acaba de hacer.
    /// actorId en null = lo genero el sistema.
    /// </summary>
    Task NotificarAsync(int destinatarioId, int? actorId, string tipo, string texto, string? link = null);

    Task<List<NotificacionDto>> GetUltimasAsync(int usuarioId, int cantidad = 10);
    Task<int> ContarNoLeidasAsync(int usuarioId, string? excluirTipo = null);
    Task MarcarLeidaAsync(int notificacionId, int usuarioId);
    Task MarcarTodasLeidasAsync(int usuarioId);

    Task<PreferenciasNotificacionDto> GetPreferenciasAsync(int usuarioId);

    /// <summary>Guarda las preferencias; falla si se quieren apagar las dos.</summary>
    Task<ResultadoOperacionDto> GuardarPreferenciasAsync(int usuarioId, PreferenciasNotificacionDto preferencias);

    /// <summary>Avisos con mail pendiente, para el servicio en segundo plano.</summary>
    Task<List<(int Id, string Mail, string Nombre, string Texto)>> GetMailsPendientesAsync(int maximo = 50);

    Task MarcarMailEnviadoAsync(int notificacionId);
}
