using ResQ.Application.DTOs;

namespace ResQ.Application.Interfaces;

public interface IFormularioService
{
    Task<FormularioDto?> GetByIdAsync(int id);

    /// <summary>SEC-02: resuelve el Id real a partir del codigo no adivinable de la URL. Null si no existe.</summary>
    Task<int?> GetIdByCodigoAsync(Guid codigo);

    /// <summary>EST-AUTO: casos en ese estado sin actividad (sin fila nueva en
    /// Historial) hace al menos esa cantidad de dias.</summary>
    Task<List<int>> GetIdsSinActualizarAsync(int idEstado, int diasSinActividad);
    Task<IEnumerable<FormularioDto>> GetAllAsync();
    Task<IEnumerable<FormularioDto>> GetByEstadoAsync(int idEstado);
    Task<IEnumerable<FormularioDto>> GetByResponsableAsync(int idUsuario);
    Task<IEnumerable<FormularioDto>> GetByPrioridadAsync(int idPrioridad);
    Task<FormularioDto> CreateAsync(FormularioDto formularioDto, int? creadorId = null);
    Task UpdateAsync(FormularioDto formularioDto, int usuarioActualId);
    Task DeleteAsync(int id);
    Task CambiarEstadoAsync(int id, int nuevoEstadoId, int usuarioId, string? comentario = null);
    Task AsignarResponsableAsync(int id, int? usuarioId, int usuarioActualId);

    /// <summary>Ids de los criterios asociados a un formulario.</summary>
    Task<List<int>> GetCriteriosIdsAsync(int formularioId);

    /// <summary>
    /// Reemplaza por completo los criterios de un formulario: borra los
    /// anteriores e inserta los nuevos. Es reemplazo y no merge porque el
    /// formulario envía siempre el conjunto completo de checkboxes marcados.
    /// Con usuarioActualId (edicion) deja en el historial los criterios agregados y quitados.
    /// </summary>
    Task ReemplazarCriteriosAsync(int formularioId, IEnumerable<int> criterioIds, int? usuarioActualId = null);
}
