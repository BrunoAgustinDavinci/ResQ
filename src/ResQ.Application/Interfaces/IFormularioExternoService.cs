using ResQ.Application.DTOs;

namespace ResQ.Application.Interfaces;

/// <summary>
/// FORM-EXT: casos mandados por terceros desde la pagina publica. Quedan
/// pendientes en una tabla aparte hasta que un supervisor o administrador los
/// acepta (se crea el caso real) o los rechaza con un motivo.
/// </summary>
public interface IFormularioExternoService
{
    /// <summary>Guarda el pedido como pendiente y avisa a supervisores y administradores.</summary>
    Task<ResultadoOperacionDto> EnviarAsync(FormularioExternoDto dto);

    /// <summary>
    /// Carga varios pedidos de la importacion del Excel como pendientes, con un
    /// solo aviso a quienes revisan. Origen queda en "Importación".
    /// </summary>
    Task<ResultadoOperacionDto> ImportarAsync(List<FormularioExternoDto> casos, int usuarioId);

    Task<List<FormularioExternoDto>> GetPendientesAsync();

    /// <summary>Cuántos casos esperan revisión (el número de la bandeja en el menú).</summary>
    Task<int> ContarPendientesAsync();

    /// <summary>
    /// Crea el caso real con la prioridad y el responsable elegidos por quien
    /// revisa (responsableId 0 = sin asignación). Exito deja el id del caso creado en IdFormulario.
    /// </summary>
    Task<ResultadoOperacionDto> AceptarAsync(int id, int usuarioId, int prioridadId, int responsableId);

    /// <summary>"Devolver": exige un motivo, que se le manda por mail a quien lo envio.</summary>
    Task<ResultadoOperacionDto> RechazarAsync(int id, int usuarioId, string motivo);
}
