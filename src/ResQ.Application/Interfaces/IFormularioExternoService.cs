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

    Task<List<FormularioExternoDto>> GetPendientesAsync();

    /// <summary>Crea el caso real. Exito deja el id del caso creado en IdFormulario.</summary>
    Task<ResultadoOperacionDto> AceptarAsync(int id, int usuarioId);

    /// <summary>Exige un motivo, que se le manda por mail a quien lo envio.</summary>
    Task<ResultadoOperacionDto> RechazarAsync(int id, int usuarioId, string motivo);
}
