using ResQ.Application.DTOs;

namespace ResQ.Application.Interfaces;

public interface IHistorialService
{
    /// <summary>
    /// Historial de una situación, del cambio más reciente al más viejo.
    /// Los ids (estado, prioridad, responsable, entidad) se devuelven como nombre.
    /// </summary>
    Task<List<HistorialDto>> GetPorFormularioAsync(int formularioId);

    /// <summary>
    /// Deja constancia de una accion sobre el caso que no pasa por FormularioService
    /// (adjuntos, comentarios). Los cambios de datos del caso los registra
    /// FormularioService, junto a la operacion que los genera.
    /// </summary>
    Task RegistrarAsync(int formularioId, int usuarioId, string comentario,
        string? campo = null, string? valorAnterior = null, string? valorNuevo = null);
}
