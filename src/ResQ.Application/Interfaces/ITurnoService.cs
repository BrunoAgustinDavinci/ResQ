using ResQ.Application.DTOs;

namespace ResQ.Application.Interfaces;

public interface ITurnoService
{
    /// <summary>Turnos de un caso, del mas proximo al mas lejano.</summary>
    Task<List<TurnoDto>> GetPorFormularioAsync(int formularioId);


    /// <summary>Alta (Id = 0) o edicion. Devuelve el motivo si algo no valida.</summary>
    Task<ResultadoOperacionDto> GuardarAsync(TurnoDto turno, int usuarioId);

    Task<ResultadoOperacionDto> EliminarAsync(int turnoId);

    /// <summary>A que caso pertenece un turno (para validar acceso antes de tocarlo). Null si no existe.</summary>
    Task<int?> GetFormularioIdAsync(int turnoId);

    /// <summary>
    /// Turnos que caen dentro de la ventana y todavia no tienen recordatorio
    /// enviado. Lo usa el servicio en segundo plano de las notificaciones.
    /// </summary>
    Task<List<TurnoDto>> GetPendientesDeRecordatorioAsync(DateTime hasta);

    Task MarcarRecordatorioEnviadoAsync(int turnoId);
}
