using BCrypt.Net;
using Microsoft.EntityFrameworkCore;
using ResQ.Application.DTOs;
using ResQ.Application.Interfaces;
using ResQ.Domain.Entities;
using ResQ.Infrastructure.Data;

namespace ResQ.Application.Services;

public class UsuarioService : IUsuarioService
{
    private readonly ResQDbContext _context;

    public UsuarioService(ResQDbContext context)
    {
        _context = context;
    }

    public async Task<UsuarioDto?> GetByIdAsync(int id)
    {
        var usuario = await _context.Usuario
            .Include(u => u.Rol)
            .FirstOrDefaultAsync(u => u.Id == id);

        return usuario == null ? null : MapToDto(usuario);
    }

    public async Task<IEnumerable<UsuarioDto>> GetAllAsync()
    {
        var usuarios = await _context.Usuario
            .Include(u => u.Rol)
            .ToListAsync();

        return usuarios.Select(MapToDto);
    }

    public async Task<UsuarioDto?> GetByEmailAsync(string email)
    {
        var usuario = await _context.Usuario
            .Include(u => u.Rol)
            .FirstOrDefaultAsync(u => u.Mail == email);

        return usuario == null ? null : MapToDto(usuario);
    }

    public async Task<UsuarioDto> CreateAsync(UsuarioDto usuarioDto, string password)
    {
        var usuario = new Usuario
        {
            Nombre = usuarioDto.Nombre,
            Apellido = usuarioDto.Apellido,
            Mail = usuarioDto.Mail,
            Contraseña = BCrypt.Net.BCrypt.HashPassword(password),
            FechaDeIngreso = DateTime.Now,
            IdRol = usuarioDto.IdRol
        };

        _context.Usuario.Add(usuario);
        await _context.SaveChangesAsync();

        return (await GetByIdAsync(usuario.Id))!;
    }

    public async Task UpdateAsync(UsuarioDto usuarioDto)
    {
        var usuario = await _context.Usuario.FindAsync(usuarioDto.Id);
        if (usuario == null) return;

        usuario.Nombre = usuarioDto.Nombre;
        usuario.Apellido = usuarioDto.Apellido;
        usuario.Mail = usuarioDto.Mail;
        usuario.IdRol = usuarioDto.IdRol;

        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(int id)
    {
        var usuario = await _context.Usuario.FindAsync(id);
        if (usuario == null) return;

        _context.Usuario.Remove(usuario);
        await _context.SaveChangesAsync();
    }

    public async Task<bool> ValidateCredentialsAsync(string email, string password)
    {
        var usuario = await _context.Usuario
            .FirstOrDefaultAsync(u => u.Mail == email);

        if (usuario == null) return false;

        // Soporte para contraseñas hasheadas (BCrypt) y texto plano (datos existentes)
        if (usuario.Contraseña.StartsWith("$2"))
            return BCrypt.Net.BCrypt.Verify(password, usuario.Contraseña);

        return usuario.Contraseña == password;
    }

    private static UsuarioDto MapToDto(Usuario usuario) => new()
    {
        Id = usuario.Id,
        Nombre = usuario.Nombre,
        Apellido = usuario.Apellido,
        Mail = usuario.Mail,
        FechaDeIngreso = usuario.FechaDeIngreso,
        IdRol = usuario.IdRol,
        NombreRol = usuario.Rol?.Nombre ?? string.Empty
    };
}
