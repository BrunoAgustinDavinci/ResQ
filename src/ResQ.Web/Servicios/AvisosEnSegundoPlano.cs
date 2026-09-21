using ResQ.Application.Interfaces;
using ResQ.Application.Services;

namespace ResQ.Web.Servicios;

/// <summary>
/// NOT-01: manda los mails pendientes y genera los recordatorios de turnos,
/// sin depender de que alguien tenga la aplicación abierta.
///
/// Corre dentro del proceso de la web (BackgroundService). Eso implica que si
/// el servidor apaga la aplicación por inactividad, el ciclo se detiene; como
/// los avisos quedan marcados como pendientes en la base, al volver se envían
/// los que faltaban en vez de perderse. En IIS conviene configurar el sitio
/// con inicio automático y sin timeout de inactividad.
/// </summary>
public class AvisosEnSegundoPlano : BackgroundService
{
    private static readonly TimeSpan Intervalo = TimeSpan.FromMinutes(2);

    /// <summary>Con cuánta anticipación se avisa un turno.</summary>
    private static readonly TimeSpan Anticipacion = TimeSpan.FromHours(48);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<AvisosEnSegundoPlano> _logger;

    public AvisosEnSegundoPlano(IServiceScopeFactory scopeFactory, ILogger<AvisosEnSegundoPlano> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(Intervalo);

        do
        {
            try
            {
                await GenerarRecordatoriosDeTurnosAsync();
                await EnviarMailsPendientesAsync();
            }
            catch (Exception ex)
            {
                // Una vuelta que falla no puede matar el servicio: se loguea y se
                // reintenta en el proximo ciclo.
                _logger.LogError(ex, "Error en el ciclo de avisos en segundo plano");
            }
        }
        while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task GenerarRecordatoriosDeTurnosAsync()
    {
        using var scope = _scopeFactory.CreateScope();
        var turnos = scope.ServiceProvider.GetRequiredService<ITurnoService>();
        var notificaciones = scope.ServiceProvider.GetRequiredService<INotificacionService>();

        foreach (var turno in await turnos.GetPendientesDeRecordatorioAsync(DateTime.Now.Add(Anticipacion)))
        {
            if (turno.IdUsuarioResponsable == 0) continue;

            // Sin actor: lo genera el sistema, no una persona.
            await notificaciones.NotificarAsync(turno.IdUsuarioResponsable, null, NotificacionService.TipoTurno,
                $"Turno {turno.Tipo.ToLower()} el {turno.FechaHora:dd/MM} a las {turno.FechaHora:HH:mm}" +
                $" — caso #SIT-{turno.IdFormulario:D3}",
                $"/?searchTerm={turno.IdFormulario}");

            await turnos.MarcarRecordatorioEnviadoAsync(turno.Id);
        }
    }

    private async Task EnviarMailsPendientesAsync()
    {
        using var scope = _scopeFactory.CreateScope();
        var notificaciones = scope.ServiceProvider.GetRequiredService<INotificacionService>();
        var email = scope.ServiceProvider.GetRequiredService<EmailService>();

        foreach (var (id, mail, nombre, texto) in await notificaciones.GetMailsPendientesAsync())
        {
            try
            {
                await email.EnviarNotificacionAsync(mail, nombre, texto);
                await notificaciones.MarcarMailEnviadoAsync(id);
            }
            catch (Exception ex)
            {
                // Queda pendiente a proposito: se reintenta en el proximo ciclo.
                _logger.LogWarning(ex, "No se pudo enviar el aviso {Id} a {Mail}", id, mail);
            }
        }
    }
}
