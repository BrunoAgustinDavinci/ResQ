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

    /// <summary>A que caso pertenece un adjunto (para validar acceso antes de tocarlo). Null si no existe.</summary>
    Task<int?> GetFormularioIdAsync(int adjuntoId);

    /// <summary>
    /// Contenido ya descifrado y nombre para mostrar de un adjunto, o null si no
    /// existe. Los archivos no se sirven como estaticos: se entregan por un
    /// controller que exige sesion iniciada.
    /// </summary>
    Task<(byte[] Contenido, string Nombre)?> ObtenerArchivoAsync(int adjuntoId);

    /// <summary>Extensiones aceptadas, para poder mostrarlas en la interfaz.</summary>
    IReadOnlyCollection<string> ExtensionesPermitidas { get; }

    long TamanoMaximoBytes { get; }
}
