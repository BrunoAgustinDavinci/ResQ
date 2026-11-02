using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ResQ.Application.Interfaces;
using ResQ.Application.Services;

namespace ResQ.Web.Controllers;

/// <summary>
/// DIR-01: lo que necesita el combo de calle mientras se edita una direccion:
/// sugerencias de calles (con su localidad y partido) y la ubicacion de una
/// calle y numero en el partido elegido. Es el mismo criterio que usa el guardado,
/// asi el punto que se ve es el que despues queda en el mapa general.
/// </summary>
[Authorize]
public class GeocodificacionController : Controller
{
    private readonly IGeocodificacionService _geocodificacion;
    private readonly IGeorefService _georef;

    public GeocodificacionController(IGeocodificacionService geocodificacion, IGeorefService georef)
    {
        _geocodificacion = geocodificacion;
        _georef = georef;
    }

    /// <summary>Calles que coinciden con lo escrito, con las de San Miguel primero.</summary>
    public async Task<IActionResult> Calles(string? q)
    {
        var calles = await _georef.BuscarCallesAsync(q ?? string.Empty);

        return Json(calles.Select(c => new
        {
            nombre = c.Nombre,
            departamentoId = c.DepartamentoId,
            departamento = c.Departamento,
            zona = c.Zona,
            alturaMinima = c.AlturaMinima,
            alturaMaxima = c.AlturaMaxima,
            delPartido = c.DepartamentoId == GeorefService.DepartamentoSanMiguel
        }));
    }

    /// <summary>
    /// Punto de una calle y numero. Primero con la cartografia oficial dentro del
    /// partido elegido (exacto); si no la tiene, una busqueda de texto en ese mismo
    /// partido (aproximada). Sin partido elegido se asume San Miguel, como siempre.
    /// </summary>
    public async Task<IActionResult> Ubicar(string? calle, string? altura, string? departamentoId, string? partido)
    {
        var sinResultado = new { ok = false, lat = 0d, lng = 0d, direccion = string.Empty, aproximada = false };
        if (string.IsNullOrWhiteSpace(calle) || string.IsNullOrWhiteSpace(altura)) return Json(sinResultado);

        var exacta = await _georef.UbicarAsync(calle, altura, departamentoId ?? string.Empty);
        if (exacta is not null)
            return Json(new { ok = true, lat = exacta.Lat, lng = exacta.Lng, direccion = exacta.Direccion, aproximada = false });

        var zona = string.IsNullOrWhiteSpace(partido) ? "San Miguel" : partido.Trim();
        var texto = DireccionGeocodificable.Armar(calle, altura, zona);
        if (texto.Length == 0 || texto.Length > 250) return Json(sinResultado);

        var aproximada = await _geocodificacion.GeocodificarAsync(texto);
        return Json(aproximada is { } c
            ? new { ok = true, lat = c.Lat, lng = c.Lng, direccion = $"{calle.Trim()} {altura.Trim()}, {zona}", aproximada = true }
            : sinResultado);
    }
}
