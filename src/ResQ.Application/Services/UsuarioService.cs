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

    public async Task<(List<UsuarioDto> Usuarios, int Total)> GetPaginadoAsync(int pagina, int tamanoPagina)
    {
        var query = _context.Usuario.Include(u => u.Rol);

        // El COUNT y el Skip/Take van en la consulta: traer toda la tabla para
        // despues descartar en memoria no escala y ademas obliga a materializar
        // filas que nunca se muestran.
        var total = await query.CountAsync();

        var usuarios = await query
            .OrderBy(u => u.Apellido).ThenBy(u => u.Nombre)
            .Skip((pagina - 1) * tamanoPagina)
            .Take(tamanoPagina)
            .ToListAsync();

        return (usuarios.Select(MapToDto).ToList(), total);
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
            IdRol = usuarioDto.IdRol,
            // PWD-01: la contraseña la eligió el administrador, es solo para el
            // alta. No debe quedar "sabida" por el admin.
            DebeCambiarContrasena = true
        };

        _context.Usuario.Add(usuario);
        await _context.SaveChangesAsync();

        return (await GetByIdAsync(usuario.Id))!;
    }

    public Task<bool> MailEnUsoAsync(string mail, int exceptoId = 0)
    {
        var m = mail.Trim().ToLower();
        return _context.Usuario.AnyAsync(u => u.Id != exceptoId && u.Mail.ToLower() == m);
    }

    public async Task UpdateAsync(UsuarioDto usuarioDto)
    {
        var usuario = await _context.Usuario.FindAsync(usuarioDto.Id);
        if (usuario == null) return;

        usuario.Nombre = usuarioDto.Nombre;
        usuario.Apellido = usuarioDto.Apellido;
        // Mail nuevo = sin verificar: tiene que confirmarlo con un código.
        if (!string.Equals(usuario.Mail, usuarioDto.Mail, StringComparison.OrdinalIgnoreCase))
            usuario.EmailVerificado = false;
        usuario.Mail = usuarioDto.Mail;
        usuario.IdRol = usuarioDto.IdRol;

        await _context.SaveChangesAsync();
    }

    public async Task<(bool Exito, string? Motivo)> DeleteAsync(int id)
    {
        var usuario = await _context.Usuario.FindAsync(id);
        if (usuario == null) return (true, null);

        // Borrado fisico: Usuario tiene FK con DeleteBehavior.Restrict desde
        // TokenAutenticacion, Historial, LogSistema y Formulario.IdUsuarioResponsable
        // (ver CRIT-06). SQL Server rechaza el DELETE si existe alguna referencia,
        // y perder esas filas de todos modos destruiria el rastro de auditoria que
        // el resto del sistema esta construyendo (ver MED-02, MED-05). Se verifica
        // antes de intentar, para devolver un motivo legible en vez de un 500.
        // Los codigos de verificacion y de MFA no cuentan como actividad: un
        // usuario recien creado ya tiene su codigo de verificacion y, si no, no
        // se lo podria borrar nunca. Se borran junto con el usuario.
        var tieneActividad =
            await _context.Historial.AnyAsync(h => h.IdUsuario == id) ||
            await _context.LogSistema.AnyAsync(l => l.IdUsuario == id) ||
            await _context.Formulario.AnyAsync(f => f.IdUsuarioResponsable == id);

        if (tieneActividad)
        {
            return (false, "No se puede eliminar: el usuario tiene actividad registrada " +
                           "(casos asignados, inicios de sesión o historial). Se puede cambiar " +
                           "el rol o reasignar sus casos en su lugar.");
        }

        _context.TokenAutenticacion.RemoveRange(_context.TokenAutenticacion.Where(t => t.IdUsuario == id));
        _context.Usuario.Remove(usuario);
        await _context.SaveChangesAsync();
        return (true, null);
    }

    /// <summary>Contraseñas erradas seguidas antes de bloquear la cuenta.</summary>
    public const int IntentosAntesDeBloquear = 3;

    /// <summary>Cuanto dura el bloqueo. Se levanta solo, sin que intervenga nadie.</summary>
    public static readonly TimeSpan DuracionBloqueo = TimeSpan.FromMinutes(15);

    public async Task<(bool Bloqueada, DateTime? Hasta)> EstadoBloqueoAsync(string email)
    {
        var usuario = await _context.Usuario.FirstOrDefaultAsync(u => u.Mail == email);
        if (usuario?.BloqueadoHasta is not DateTime hasta) return (false, null);

        return hasta > DateTime.Now ? (true, hasta) : (false, null);
    }

    public async Task RegistrarIntentoFallidoAsync(string email)
    {
        // Mail inexistente: no se hace nada. Contar intentos por mail desconocido
        // no protege de nada y crearia filas por cada mail probado.
        var usuario = await _context.Usuario.FirstOrDefaultAsync(u => u.Mail == email);
        if (usuario == null) return;

        usuario.IntentosFallidos++;
        if (usuario.IntentosFallidos >= IntentosAntesDeBloquear)
            usuario.BloqueadoHasta = DateTime.Now.Add(DuracionBloqueo);

        await _context.SaveChangesAsync();
    }

    public async Task ReiniciarIntentosAsync(string email)
    {
        var usuario = await _context.Usuario.FirstOrDefaultAsync(u => u.Mail == email);
        if (usuario == null || (usuario.IntentosFallidos == 0 && usuario.BloqueadoHasta == null)) return;

        usuario.IntentosFallidos = 0;
        usuario.BloqueadoHasta = null;
        await _context.SaveChangesAsync();
    }

    public async Task<(bool Exito, string? Motivo)> CambiarContrasenaAsync(int usuarioId, string nueva)
    {
        var errorPolitica = PoliticaContrasena.Validar(nueva);
        if (errorPolitica is not null) return (false, errorPolitica);

        var usuario = await _context.Usuario.FindAsync(usuarioId);
        if (usuario == null) return (false, "No se encontró el usuario.");

        usuario.Contraseña = BCrypt.Net.BCrypt.HashPassword(nueva.Trim());
        // Cambiar la contraseña tambien destraba la cuenta: es la salida cuando
        // alguien se bloqueo por olvidarsela.
        usuario.IntentosFallidos = 0;
        usuario.BloqueadoHasta = null;
        // PWD-01: cualquier cambio de contraseña (forzado o no) cumple el objetivo.
        usuario.DebeCambiarContrasena = false;
        await _context.SaveChangesAsync();
        return (true, null);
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

    public async Task<List<OpcionDto>> GetRolesAsync() =>
        await _context.Rol
            .OrderBy(r => r.Id)
            .Select(r => new OpcionDto { Id = r.Id, Nombre = r.Nombre })
            .ToListAsync();

    public async Task<(bool Exito, string? Motivo)> ActualizarPerfilAsync(
        int id, string nombre, string apellido, string mail, string? fotoPerfil)
    {
        var usuario = await _context.Usuario.FindAsync(id);
        if (usuario == null) return (false, "No se encontró el usuario.");

        // El mail es la identidad con la que se inicia sesion: si se repite, dos
        // cuentas quedarian compitiendo por el mismo login.
        var mailEnUso = await _context.Usuario.AnyAsync(u => u.Id != id && u.Mail == mail);
        if (mailEnUso) return (false, "Ese email ya está usado por otra cuenta.");

        // Cambiar el mail invalida la verificacion: el nuevo todavia no se probo.
        if (!string.Equals(usuario.Mail, mail, StringComparison.OrdinalIgnoreCase))
            usuario.EmailVerificado = false;

        usuario.Nombre = nombre;
        usuario.Apellido = apellido;
        usuario.Mail = mail;
        if (fotoPerfil is not null) usuario.FotoPerfil = fotoPerfil;

        await _context.SaveChangesAsync();
        return (true, null);
    }

    public async Task MarcarEmailVerificadoAsync(int id)
    {
        var usuario = await _context.Usuario.FindAsync(id);
        if (usuario == null) return;

        usuario.EmailVerificado = true;
        await _context.SaveChangesAsync();
    }

    private static UsuarioDto MapToDto(Usuario usuario) => new()
    {
        Id = usuario.Id,
        Nombre = usuario.Nombre,
        Apellido = usuario.Apellido,
        Mail = usuario.Mail,
        FechaDeIngreso = usuario.FechaDeIngreso,
        IdRol = usuario.IdRol,
        NombreRol = usuario.Rol?.Nombre ?? string.Empty,
        EmailVerificado = usuario.EmailVerificado,
        FotoPerfil = usuario.FotoPerfil,
        DebeCambiarContrasena = usuario.DebeCambiarContrasena
    };
}
