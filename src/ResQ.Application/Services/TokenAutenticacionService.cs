using Microsoft.EntityFrameworkCore;
using ResQ.Application.Interfaces;
using ResQ.Domain.Entities;
using ResQ.Infrastructure.Data;
using System.Security.Cryptography;

namespace ResQ.Application.Services;

public class TokenAutenticacionService : ITokenAutenticacionService
{
    private readonly ResQDbContext _context;
    private readonly EncryptionService _cifrado;

    private const string TipoMfa = "MFA";
    private const string TipoVerificacion = "Verificacion";
    private const string TipoRecuperacion = "Recuperacion";

    public static readonly TimeSpan VigenciaMfa = TimeSpan.FromMinutes(1);
    private static readonly TimeSpan VigenciaVerificacion = TimeSpan.FromHours(24);
    private static readonly TimeSpan VigenciaRecuperacion = TimeSpan.FromHours(1);

    public TokenAutenticacionService(ResQDbContext context, EncryptionService cifrado)
    {
        _context = context;
        _cifrado = cifrado;
    }

    public Task<string> GenerarCodigoMfaAsync(int usuarioId) =>
        GenerarAsync(usuarioId, TipoMfa, VigenciaMfa);

    public Task<string> GenerarCodigoVerificacionAsync(int usuarioId) =>
        GenerarAsync(usuarioId, TipoVerificacion, VigenciaVerificacion);

    public Task<string> GenerarCodigoRecuperacionAsync(int usuarioId) =>
        GenerarAsync(usuarioId, TipoRecuperacion, VigenciaRecuperacion);

    public Task<bool> ConsumirCodigoRecuperacionAsync(int usuarioId, string codigo) =>
        ConsumirAsync(usuarioId, codigo, TipoRecuperacion);

    public Task<bool> ConsumirCodigoMfaAsync(int usuarioId, string codigo) =>
        ConsumirAsync(usuarioId, codigo, TipoMfa);

    public Task<bool> ConsumirCodigoVerificacionAsync(int usuarioId, string codigo) =>
        ConsumirAsync(usuarioId, codigo, TipoVerificacion);

    private async Task<string> GenerarAsync(int usuarioId, string tipo, TimeSpan vigencia)
    {
        // Los códigos anteriores del mismo tipo se invalidan: si alguien pide un
        // código nuevo, el viejo no debería seguir sirviendo.
        var vigentes = await _context.TokenAutenticacion
            .Where(t => t.IdUsuario == usuarioId && t.TipoToken == tipo && t.EsValido)
            .ToListAsync();
        vigentes.ForEach(t => t.EsValido = false);

        var codigo = GenerarCodigoDeSeisDigitos();

        _context.TokenAutenticacion.Add(new TokenAutenticacion
        {
            IdUsuario = usuarioId,
            Token = _cifrado.Encrypt(codigo)!,
            TipoToken = tipo,
            FechaGeneracion = DateTime.Now,
            FechaExpiracion = DateTime.Now.Add(vigencia),
            EsValido = true
        });

        await _context.SaveChangesAsync();
        return codigo;
    }

    private async Task<bool> ConsumirAsync(int usuarioId, string codigo, string tipo)
    {
        // El código se guarda cifrado (no se puede buscar por igualdad): se traen
        // los vigentes del usuario, que son pocos, y se comparan descifrados.
        // Hora calculada aca: dentro del Where seria GETDATE(), en UTC en Azure SQL.
        var ahora = DateTime.Now;
        var vigentes = await _context.TokenAutenticacion
            .Where(t => t.IdUsuario == usuarioId && t.TipoToken == tipo && t.EsValido && t.FechaExpiracion > ahora)
            .ToListAsync();
        var token = vigentes.FirstOrDefault(t => _cifrado.Decrypt(t.Token) == codigo);

        if (token is null) return false;

        token.EsValido = false;
        await _context.SaveChangesAsync();
        return true;
    }

    /// <summary>
    /// Se usa RandomNumberGenerator y no Random: el código es un factor de
    /// autenticación, y Random es predecible a partir de su semilla.
    /// </summary>
    private static string GenerarCodigoDeSeisDigitos() =>
        RandomNumberGenerator.GetInt32(100_000, 1_000_000).ToString();
}
