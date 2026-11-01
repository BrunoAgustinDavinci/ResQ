using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ResQ.Application.Interfaces;
using ResQ.Application.Services;

namespace ResQ.Web.Controllers;

/// <summary>
/// Ubica una direccion en el mapa mientras se la edita en el detalle de la
/// situacion, con el mismo geocodificador y el mismo formato de direccion que
/// usa el guardado: el pin que se ve es el que despues queda en el mapa general.
/// </summary>
[Authorize]
public class GeocodificacionController : Controller
{
    private readonly IGeocodificacionService _geocodificacion;

    public GeocodificacionController(IGeocodificacionService geocodificacion)
    {
        _geocodificacion = geocodificacion;
    }

    public async Task<IActionResult> Buscar(string? calle, string? altura)
    {
        var direccion = DireccionGeocodificable.Armar(calle, altura);
        if (direccion.Length == 0 || direccion.Length > 250) return Json(new { ok = false, lat = 0d, lng = 0d });

        var coordenadas = await _geocodificacion.GeocodificarAsync(direccion);
        return Json(coordenadas is { } c
            ? new { ok = true, lat = c.Lat, lng = c.Lng }
            : new { ok = false, lat = 0d, lng = 0d });
    }
}
