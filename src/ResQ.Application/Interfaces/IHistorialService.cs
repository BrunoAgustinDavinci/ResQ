using ResQ.Application.DTOs;

namespace ResQ.Application.Interfaces;

public interface IHistorialService
{
    /// <summary>
    /// Historial de una situación, del cambio más reciente al más viejo.
    /// La escritura del historial vive en FormularioService, junto a las
    /// operaciones que lo generan.
    /// </summary>
    Task<List<HistorialDto>> GetPorFormularioAsync(int formularioId);
}
