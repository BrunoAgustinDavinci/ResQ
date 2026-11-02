using ResQ.Application.DTOs;

namespace ResQ.Application.Interfaces;

/// <summary>
/// DIR-01: buscador de calles y de direcciones de la API oficial Georef
/// (datos.gob.ar). Nunca tira excepcion: si el servicio no responde devuelve
/// vacio / null y el campo de direccion sigue funcionando como texto libre.
/// </summary>
public interface IGeorefService
{
    /// <summary>
    /// Calles de la provincia de Buenos Aires cuyo nombre coincide con el texto,
    /// con las de San Miguel primero. Vacio si hay menos de 3 letras.
    /// </summary>
    Task<List<CalleSugeridaDto>> BuscarCallesAsync(string texto);

    /// <summary>Punto de una calle y numero dentro de un partido. Null si no la encuentra.</summary>
    Task<UbicacionDto?> UbicarAsync(string calle, string altura, string departamentoId);
}
