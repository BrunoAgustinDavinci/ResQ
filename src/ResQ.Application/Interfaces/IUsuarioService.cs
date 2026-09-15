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
    Task<UsuarioDto> CreateAsync(UsuarioDto usuarioDto, string password);
    Task UpdateAsync(UsuarioDto usuarioDto);
    Task<(bool Exito, string? Motivo)> DeleteAsync(int id);
    Task<bool> ValidateCredentialsAsync(string email, string password);
    Task MarcarEmailVerificadoAsync(int id);

    /// <summary>Roles disponibles, para el desplegable del ABM de usuarios.</summary>
    Task<List<OpcionDto>> GetRolesAsync();
}
