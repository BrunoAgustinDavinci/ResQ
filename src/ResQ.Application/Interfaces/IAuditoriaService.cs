namespace ResQ.Application.Interfaces;

/// <summary>
/// Registro de acciones sensibles en LogSistema. Es distinto del Historial:
/// el Historial sigue los cambios de una situación, esto sigue acciones sobre
/// el sistema (inicios de sesión, borrados).
/// </summary>
public interface IAuditoriaService
{
    Task RegistrarAsync(int usuarioId, string accion, string tablaAfectada, string? detalle = null);
}
