using ResQ.Application.DTOs;

namespace ResQ.Application.Interfaces;

public interface IFormularioService
{
    Task<FormularioDto?> GetByIdAsync(int id);
    Task<IEnumerable<FormularioDto>> GetAllAsync();
    Task<IEnumerable<FormularioDto>> GetByEstadoAsync(int idEstado);
    Task<IEnumerable<FormularioDto>> GetByResponsableAsync(int idUsuario);
    Task<IEnumerable<FormularioDto>> GetByPrioridadAsync(int idPrioridad);
    Task<FormularioDto> CreateAsync(FormularioDto formularioDto);
    Task UpdateAsync(FormularioDto formularioDto, int usuarioActualId);
    Task DeleteAsync(int id);
    Task CambiarEstadoAsync(int id, int nuevoEstadoId, int usuarioId, string? comentario = null);
    Task AsignarResponsableAsync(int id, int usuarioId, int usuarioActualId);
}
