using ResQ.Application.DTOs;

namespace ResQ.Application.Interfaces;

public interface IComentarioService
{
    /// <summary>Comentarios de un caso, del mas viejo al mas nuevo (orden de lectura de un foro).</summary>
    Task<List<ComentarioDto>> GetPorFormularioAsync(int formularioId);

    Task<ResultadoOperacionDto> PublicarAsync(int formularioId, int usuarioId, string texto);

    /// <summary>Solo el autor puede editar su comentario.</summary>
    Task<ResultadoOperacionDto> EditarAsync(int comentarioId, int usuarioId, string texto);

    /// <summary>A que caso pertenece un comentario (para validar acceso antes de tocarlo). Null si no existe.</summary>
    Task<int?> GetFormularioIdAsync(int comentarioId);
}
