using Microsoft.EntityFrameworkCore;
using ResQ.Application.DTOs;
using ResQ.Application.Interfaces;
using ResQ.Domain.Entities;
using ResQ.Infrastructure.Data;

namespace ResQ.Application.Services;

/// <summary>
/// Adjuntos de una situación: validación, guardado en disco y registro en base.
///
/// La ruta física base se recibe por constructor (no se deduce con
/// Directory.GetCurrentDirectory) para que la capa Application no dependa del
/// entorno de hosting y para que los tests puedan apuntar a un directorio temporal.
/// </summary>
public class AdjuntoService : IAdjuntoService
{
    private readonly ResQDbContext _context;
    private readonly string _rutaBase;
    private readonly EncryptionService _enc;

    private const string CarpetaUploads = "uploads";

    // Imagenes, PDF, Word y Excel. SVG queda afuera a proposito: es XML con
    // posible JavaScript y se sirve desde wwwroot, seria un XSS almacenado.
    private static readonly string[] _extensionesPermitidas =
    {
        ".pdf",
        ".jpg", ".jpeg", ".png", ".gif", ".webp", ".bmp", ".tif", ".tiff", ".heic",
        ".doc", ".docx",
        ".xls", ".xlsx"
    };

    public IReadOnlyCollection<string> ExtensionesPermitidas => _extensionesPermitidas;
    public long TamanoMaximoBytes => 5 * 1024 * 1024;

    public AdjuntoService(ResQDbContext context, string rutaBase, EncryptionService enc)
    {
        _context = context;
        _rutaBase = rutaBase;
        _enc = enc;
    }

    public async Task<List<AdjuntoDto>> GetPorFormularioAsync(int formularioId) =>
        await _context.Adjunto
            .Where(a => a.IdFormulario == formularioId)
            .OrderBy(a => a.Id)
            .Select(a => new AdjuntoDto
            {
                Id = a.Id,
                IdFormulario = a.IdFormulario,
                Nombre = a.Nombre,
                Ruta = a.Ruta
            })
            .ToListAsync();

    public async Task<ResultadoOperacionDto> GuardarAsync(
        int formularioId, string nombreArchivo, long tamanoBytes, Stream contenido)
    {
        if (tamanoBytes <= 0)
            return ResultadoOperacionDto.Error("El archivo está vacío.");

        if (tamanoBytes > TamanoMaximoBytes)
            return ResultadoOperacionDto.Error("El archivo supera el tamaño máximo de 5 MB.");

        var extension = Path.GetExtension(nombreArchivo).ToLowerInvariant();
        if (!_extensionesPermitidas.Contains(extension))
            return ResultadoOperacionDto.Error(
                "Solo se permiten archivos PDF, imágenes (JPG, PNG, GIF) y documentos Word.");

        // GetFileNameWithoutExtension descarta cualquier componente de directorio,
        // asi que un nombre como "..\..\algo.pdf" queda en "algo".
        var baseNombre = Path.GetFileNameWithoutExtension(nombreArchivo).Replace(" ", "_");
        if (string.IsNullOrWhiteSpace(baseNombre))
            baseNombre = "adjunto";

        var nombreSeguro = baseNombre + extension;

        var carpeta = Path.Combine(_rutaBase, CarpetaUploads, formularioId.ToString());
        Directory.CreateDirectory(carpeta);

        // En disco va con un nombre unico; el nombre original queda solo para
        // mostrar. Antes dos archivos con el mismo nombre se pisaban en disco
        // pero dejaban dos filas, y borrar una borraba el archivo de la otra.
        var nombreEnDisco = $"{Guid.NewGuid():N}{extension}";
        var rutaFisica = Path.Combine(carpeta, nombreEnDisco);

        // El archivo se guarda cifrado (SEG-06): un informe o una foto del caso
        // no pueden quedar legibles para quien tenga acceso al disco.
        using (var memoria = new MemoryStream())
        {
            await contenido.CopyToAsync(memoria);
            await File.WriteAllBytesAsync(rutaFisica, _enc.EncryptBytes(memoria.ToArray()));
        }

        _context.Adjunto.Add(new Adjunto
        {
            IdFormulario = formularioId,
            Nombre = nombreSeguro,
            Ruta = $"/{CarpetaUploads}/{formularioId}/{nombreEnDisco}"
        });
        await _context.SaveChangesAsync();

        return new ResultadoOperacionDto { Exito = true, IdFormulario = formularioId, Descripcion = nombreSeguro };
    }

    public async Task<int?> GetFormularioIdAsync(int adjuntoId) =>
        await _context.Adjunto.Where(a => a.Id == adjuntoId).Select(a => (int?)a.IdFormulario).FirstOrDefaultAsync();

    public async Task<(byte[] Contenido, string Nombre)?> ObtenerArchivoAsync(int adjuntoId)
    {
        var adjunto = await _context.Adjunto.FindAsync(adjuntoId);
        if (adjunto is null) return null;

        var rutaFisica = ResolverRutaFisicaSegura(adjunto.Ruta);
        if (rutaFisica is null || !File.Exists(rutaFisica)) return null;

        // DecryptBytes deja pasar tal cual un archivo viejo guardado en claro.
        return (_enc.DecryptBytes(await File.ReadAllBytesAsync(rutaFisica)), adjunto.Nombre);
    }

    /// <summary>Ruta fisica de un adjunto, o null si la ruta guardada sale de la carpeta.</summary>
    public string? RutaFisica(string rutaGuardada) => ResolverRutaFisicaSegura(rutaGuardada);

    public async Task<ResultadoOperacionDto> EliminarAsync(int adjuntoId)
    {
        var adjunto = await _context.Adjunto.FindAsync(adjuntoId);
        if (adjunto is null)
            return ResultadoOperacionDto.Error("El adjunto no existe.");

        var rutaFisica = ResolverRutaFisicaSegura(adjunto.Ruta);

        // El registro se borra igual aunque el archivo físico ya no esté: dejar
        // la fila apuntando a un archivo inexistente es peor que perder el archivo.
        if (rutaFisica is not null && File.Exists(rutaFisica))
            File.Delete(rutaFisica);

        _context.Adjunto.Remove(adjunto);
        await _context.SaveChangesAsync();

        return new ResultadoOperacionDto { Exito = true, IdFormulario = adjunto.IdFormulario, Descripcion = adjunto.Nombre };
    }

    /// <summary>
    /// Traduce la ruta web guardada a una ruta física, verificando que el
    /// resultado quede dentro de la carpeta de uploads. Sin esta verificación,
    /// un valor manipulado en la columna Ruta permitiría borrar archivos
    /// arbitrarios del servidor.
    /// </summary>
    private string? ResolverRutaFisicaSegura(string rutaWeb)
    {
        var raizUploads = Path.GetFullPath(Path.Combine(_rutaBase, CarpetaUploads));
        var candidata = Path.GetFullPath(Path.Combine(_rutaBase, rutaWeb.TrimStart('/', '\\')));

        var dentroDeUploads = candidata.StartsWith(
            raizUploads + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);

        return dentroDeUploads ? candidata : null;
    }
}
