using Microsoft.EntityFrameworkCore;
using ResQ.Application.DTOs;
using ResQ.Application.Interfaces;
using ResQ.Domain.Entities;
using ResQ.Infrastructure.Data;

namespace ResQ.Application.Services;

public class ComentarioService : IComentarioService
{
    public const int LargoMaximo = 2000;

    private readonly ResQDbContext _context;
    private readonly EncryptionService _enc;

    public ComentarioService(ResQDbContext context, EncryptionService enc)
    {
        _context = context;
        _enc = enc;
    }

    public async Task<List<ComentarioDto>> GetPorFormularioAsync(int formularioId)
    {
        var comentarios = await _context.Comentario
            .Include(c => c.Usuario)
            .Where(c => c.IdFormulario == formularioId)
            .OrderBy(c => c.FechaCreacion).ThenBy(c => c.Id)
            .ToListAsync();

        return comentarios.Select(c => new ComentarioDto
        {
            Id = c.Id,
            IdUsuario = c.IdUsuario,
            Autor = c.Usuario is null ? "Usuario eliminado" : $"{c.Usuario.Nombre} {c.Usuario.Apellido}",
            FotoAutor = c.Usuario?.FotoPerfil,
            Texto = _enc.Decrypt(c.Texto),
            FechaCreacion = c.FechaCreacion,
            FechaEdicion = c.FechaEdicion
        }).ToList();
    }

    public async Task<ResultadoOperacionDto> PublicarAsync(int formularioId, int usuarioId, string texto)
    {
        var error = Validar(texto);
        if (error is not null) return ResultadoOperacionDto.Error(error);

        if (!await _context.Formulario.AnyAsync(f => f.Id == formularioId))
            return ResultadoOperacionDto.Error("El caso no existe.");

        _context.Comentario.Add(new Comentario
        {
            IdFormulario = formularioId,
            IdUsuario = usuarioId,
            Texto = _enc.Encrypt(texto.Trim()),
            FechaCreacion = DateTime.Now
        });
        await _context.SaveChangesAsync();
        return new ResultadoOperacionDto { Exito = true, IdFormulario = formularioId };
    }

    public async Task<ResultadoOperacionDto> EditarAsync(int comentarioId, int usuarioId, string texto)
    {
        var error = Validar(texto);
        if (error is not null) return ResultadoOperacionDto.Error(error);

        var comentario = await _context.Comentario.FindAsync(comentarioId);
        if (comentario is null) return ResultadoOperacionDto.Error("El comentario no existe.");

        // La regla se valida aca y no solo ocultando el boton: el pedido puede
        // armarse a mano sin pasar por la pantalla.
        if (comentario.IdUsuario != usuarioId)
            return ResultadoOperacionDto.Error("Solo quien escribió el comentario puede editarlo.");

        // HIS-01: el texto anterior queda en Descripcion para que quede en el
        // historial (cifrado ahi tambien, ver HistorialService).
        var textoAnterior = _enc.Decrypt(comentario.Texto);
        comentario.Texto = _enc.Encrypt(texto.Trim());
        comentario.FechaEdicion = DateTime.Now;
        await _context.SaveChangesAsync();
        return new ResultadoOperacionDto { Exito = true, IdFormulario = comentario.IdFormulario, Descripcion = textoAnterior };
    }

    public async Task<int?> GetFormularioIdAsync(int comentarioId) =>
        await _context.Comentario.Where(c => c.Id == comentarioId).Select(c => (int?)c.IdFormulario).FirstOrDefaultAsync();

    private static string? Validar(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto)) return "El comentario no puede estar vacío.";
        if (texto.Trim().Length > LargoMaximo) return $"El comentario no puede superar los {LargoMaximo} caracteres.";
        return null;
    }
}
