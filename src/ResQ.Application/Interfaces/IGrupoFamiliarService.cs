using ResQ.Application.DTOs;

namespace ResQ.Application.Interfaces;

public interface IGrupoFamiliarService
{
    /// <summary>Otros casos del mismo grupo familiar; vacio si el caso no tiene grupo.</summary>
    Task<List<CasoRelacionadoDto>> GetHermanosAsync(int formularioId);

    /// <summary>
    /// Marca dos casos como familiares. Si ninguno tiene grupo, crea uno; si
    /// uno ya tiene, el otro se suma; si ya son hermanos, no hace nada. Falla
    /// si ambos ya pertenecen a grupos distintos (no fusiona grupos).
    /// </summary>
    Task<ResultadoOperacionDto> VincularAsync(int formularioId, int otroFormularioId, int usuarioActualId);

    /// <summary>
    /// Saca al caso de su grupo familiar. Si al grupo le queda un solo
    /// integrante, tambien se le saca a ese y el grupo se elimina.
    /// </summary>
    Task<ResultadoOperacionDto> DesvincularAsync(int formularioId, int usuarioActualId);
}
