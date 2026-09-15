using ResQ.Application.DTOs;

namespace ResQ.Application.Interfaces;

public interface IAdjuntoService
{
    Task<List<AdjuntoDto>> GetPorFormularioAsync(int formularioId);

    /// <summary>
    /// Valida tipo y tamaño, guarda el archivo en disco y registra el adjunto.
    /// El nombre se sanea antes de usarlo como nombre de archivo.
    /// </summary>
    Task<ResultadoOperacionDto> GuardarAsync(
        int formularioId, string nombreArchivo, long tamanoBytes, Stream contenido);

    Task<ResultadoOperacionDto> EliminarAsync(int adjuntoId);

    /// <summary>Extensiones aceptadas, para poder mostrarlas en la interfaz.</summary>
    IReadOnlyCollection<string> ExtensionesPermitidas { get; }

    long TamanoMaximoBytes { get; }
}
