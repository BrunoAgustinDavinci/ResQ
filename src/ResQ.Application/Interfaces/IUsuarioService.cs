using ResQ.Application.DTOs;

namespace ResQ.Application.Interfaces;

public interface IUsuarioService
{
    Task<UsuarioDto?> GetByIdAsync(int id);
    Task<IEnumerable<UsuarioDto>> GetAllAsync();

    /// <summary>
    /// Devuelve una pagina de usuarios junto con el total, paginando en la
    /// consulta y no en memoria.
    /// </summary>
    Task<(List<UsuarioDto> Usuarios, int Total)> GetPaginadoAsync(int pagina, int tamanoPagina);
    Task<UsuarioDto?> GetByEmailAsync(string email);
    Task<bool> MailEnUsoAsync(string mail, int exceptoId = 0);
    Task<UsuarioDto> CreateAsync(UsuarioDto usuarioDto, string password);
    Task UpdateAsync(UsuarioDto usuarioDto);
    Task<(bool Exito, string? Motivo)> DeleteAsync(int id, int usuarioActualId);
    Task<bool> ValidateCredentialsAsync(string email, string password);

    /// <summary>SEG-01: si la cuenta esta bloqueada por intentos fallidos y hasta cuando.</summary>
    Task<(bool Bloqueada, DateTime? Hasta)> EstadoBloqueoAsync(string email);

    Task RegistrarIntentoFallidoAsync(string email);
    Task ReiniciarIntentosAsync(string email);

    /// <summary>Guarda la contraseña hasheada y destraba la cuenta.</summary>
    Task<(bool Exito, string? Motivo)> CambiarContrasenaAsync(int usuarioId, string nueva);
    Task MarcarEmailVerificadoAsync(int id);

    /// <summary>
    /// Actualiza los datos que el propio usuario puede cambiar desde su perfil.
    /// No toca el rol: eso es del ABM y solo lo hace un administrador.
    /// fotoPerfil en null deja la foto actual como esta.
    /// </summary>
    Task<(bool Exito, string? Motivo)> ActualizarPerfilAsync(
        int id, string nombre, string apellido, string mail, string? fotoPerfil);

    /// <summary>Roles disponibles, para el desplegable del ABM de usuarios.</summary>
    Task<List<OpcionDto>> GetRolesAsync();
}
