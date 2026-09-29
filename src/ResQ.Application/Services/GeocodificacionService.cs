using System.Globalization;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Logging;
using ResQ.Application.Interfaces;

namespace ResQ.Application.Services;

/// <summary>
/// MAPA-01: geocodifica con Nominatim (OpenStreetMap), gratis y sin API key.
/// Se usa solo al guardar un caso (alta o edicion de la direccion), nunca en
/// lote, asi que un pedido por accion queda comodo dentro de la politica de
/// uso de Nominatim (maximo 1 request/segundo).
/// </summary>
public class GeocodificacionService : IGeocodificacionService
{
    private readonly HttpClient _http;
    private readonly ILogger<GeocodificacionService> _logger;

    public GeocodificacionService(HttpClient http, ILogger<GeocodificacionService> logger)
    {
        _http = http;
        _logger = logger;
    }

    public async Task<(double Lat, double Lng)?> GeocodificarAsync(string direccion)
    {
        if (string.IsNullOrWhiteSpace(direccion)) return null;

        try
        {
            var url = $"search?q={Uri.EscapeDataString(direccion)}&format=json&limit=1";
            var resultados = await _http.GetFromJsonAsync<List<ResultadoNominatim>>(url);
            var primero = resultados?.FirstOrDefault();
            if (primero is null) return null;

            return (
                double.Parse(primero.Lat, CultureInfo.InvariantCulture),
                double.Parse(primero.Lon, CultureInfo.InvariantCulture));
        }
        catch (Exception ex)
        {
            // No poder geocodificar no puede tirar abajo el guardado del caso:
            // el caso vale sin coordenadas, simplemente no aparece en el mapa.
            _logger.LogWarning(ex, "No se pudo geocodificar la dirección '{Direccion}'", direccion);
            return null;
        }
    }

    private class ResultadoNominatim
    {
        [JsonPropertyName("lat")]
        public string Lat { get; set; } = string.Empty;

        [JsonPropertyName("lon")]
        public string Lon { get; set; } = string.Empty;
    }
}
