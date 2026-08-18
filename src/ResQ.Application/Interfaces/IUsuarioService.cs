using ResQ.Application.DTOs;

namespace ResQ.Application.Interfaces;

public interface IUsuarioService
{
    Task<UsuarioDto?> GetByIdAsync(int id);
    Task<IEnumerable<UsuarioDto>> GetAllAsync();
    Task<UsuarioDto?> GetByEmailAsync(string email);
    Task<UsuarioDto> CreateAsync(UsuarioDto usuarioDto, string password);
    Task UpdateAsync(UsuarioDto usuarioDto);
    Task<(bool Exito, string? Motivo)> DeleteAsync(int id);
    Task<bool> ValidateCredentialsAsync(string email, string password);
    Task MarcarEmailVerificadoAsync(int id);
}
