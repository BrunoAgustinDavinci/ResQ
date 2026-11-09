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

    private DateTime _edadesAl = DateTime.MinValue;   // último día en que se recalcularon las edades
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
                if (_edadesAl != DateTime.Today)
                {
                    using var scope = _scopeFactory.CreateScope();
                    await MantenimientoService.RecalcularEdadesAsync(scope.ServiceProvider.GetRequiredService<ResQ.Infrastructure.Data.ResQDbContext>());
                    _edadesAl = DateTime.Today;
                }
                await GenerarRecordatoriosDeTurnosAsync();
                await EnviarMailsPendientesAsync();
                await TransicionarEstadosVencidosAsync();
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

    /// <summary>
    /// EST-AUTO: un caso que se queda N dias sin actividad en un estado con
    /// transicion automatica configurada (ver Estado.DiasParaAutoTransicion)
    /// pasa solo al estado destino. El propio CambiarEstadoAsync deja
    /// constancia en el historial, asi que resetea el reloj de "sin actividad"
    /// y no vuelve a dispararse hasta que pasen otra vez esos dias.
    /// </summary>
    private async Task TransicionarEstadosVencidosAsync()
    {
        using var scope = _scopeFactory.CreateScope();
        var catalogo = scope.ServiceProvider.GetRequiredService<ICatalogoService>();
        var formularios = scope.ServiceProvider.GetRequiredService<IFormularioService>();

        foreach (var estado in await catalogo.GetEstadosAsync())
        {
            if (estado.DiasParaAutoTransicion is not int dias || estado.IdEstadoDestinoAutoTransicion is not int destino)
                continue;

            foreach (var formularioId in await formularios.GetIdsSinActualizarAsync(estado.Id, dias))
            {
                var formulario = await formularios.GetByIdAsync(formularioId);
                if (formulario == null) continue;

                // Sin un usuario "sistema" en la base, el actor que queda en el
                // historial es el responsable del caso (o un administrador si no
                // tiene); el comentario aclara que fue automatico.
                var actor = formulario.IdUsuarioResponsable ?? await IdAdministradorAsync(scope);
                if (actor is null) continue;
                await formularios.CambiarEstadoAsync(formularioId, destino, actor.Value,
                    $"Transición automática: sin actividad por {dias} día(s)");
            }
        }
    }

    private static async Task<int?> IdAdministradorAsync(IServiceScope scope) =>
        (await scope.ServiceProvider.GetRequiredService<IUsuarioService>().GetAllAsync())
            .FirstOrDefault(u => u.NombreRol == ResQ.Domain.Common.RolesSistema.Administrador)?.Id;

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
