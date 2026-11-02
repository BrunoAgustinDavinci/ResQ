using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using ResQ.Application.DTOs;
using ResQ.Application.Interfaces;

namespace ResQ.Application.Services;

public class GeorefService : IGeorefService
{
    /// <summary>Codigo de la provincia de Buenos Aires en Georef.</summary>
    public const string ProvinciaBuenosAires = "06";

    /// <summary>Codigo del partido de San Miguel: sus calles se listan primero.</summary>
    public const string DepartamentoSanMiguel = "06760";

    public const int MinimoLetras = 3;
    private const int MaximoSugerencias = 15;

    private readonly HttpClient _http;
    private readonly ILogger<GeorefService> _logger;

    public GeorefService(HttpClient http, ILogger<GeorefService> logger)
    {
        _http = http;
        _logger = logger;
    }

    public async Task<List<CalleSugeridaDto>> BuscarCallesAsync(string texto)
    {
        texto = texto?.Trim() ?? string.Empty;
        if (texto.Length < MinimoLetras) return new();

        try
        {
            // max alto a proposito: una calle comun (Mitre, San Martin) esta en decenas de
            // partidos y si se cortara antes, las de San Miguel podrian quedar afuera.
            using var doc = await PedirAsync(
                $"calles?nombre={Uri.EscapeDataString(texto)}&provincia={ProvinciaBuenosAires}&max=200");
            if (doc is null) return new();

            return doc.RootElement.GetProperty("calles").EnumerateArray()
                .Select(ASugerencia)
                .Where(c => c is not null)
                .Select(c => c!)
                .DistinctBy(c => (c.Nombre, c.DepartamentoId, c.Localidad))
                .OrderByDescending(c => c.DepartamentoId == DepartamentoSanMiguel)
                .ThenBy(c => c.Nombre, StringComparer.CurrentCultureIgnoreCase)
                .ThenBy(c => c.Departamento, StringComparer.CurrentCultureIgnoreCase)
                .Take(MaximoSugerencias)
                .ToList();
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "No se pudieron buscar calles para '{Texto}'", texto);
            return new();
        }
    }

    public async Task<UbicacionDto?> UbicarAsync(string calle, string altura, string departamentoId)
    {
        if (string.IsNullOrWhiteSpace(calle) || string.IsNullOrWhiteSpace(altura) || string.IsNullOrWhiteSpace(departamentoId))
            return null;

        try
        {
            var direccion = $"{calle.Trim()} {altura.Trim()}";
            using var doc = await PedirAsync(
                $"direcciones?direccion={Uri.EscapeDataString(direccion)}&provincia={ProvinciaBuenosAires}" +
                $"&departamento={Uri.EscapeDataString(departamentoId.Trim())}&max=1");
            if (doc is null) return null;

            var primera = doc.RootElement.GetProperty("direcciones").EnumerateArray().FirstOrDefault();
            if (primera.ValueKind != JsonValueKind.Object) return null;

            var ubicacion = primera.GetProperty("ubicacion");
            if (ubicacion.GetProperty("lat").ValueKind != JsonValueKind.Number ||
                ubicacion.GetProperty("lon").ValueKind != JsonValueKind.Number)
                return null;

            return new UbicacionDto
            {
                Lat = ubicacion.GetProperty("lat").GetDouble(),
                Lng = ubicacion.GetProperty("lon").GetDouble(),
                Direccion = ArreglarNomenclatura(primera.GetProperty("nomenclatura").GetString())
            };
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "No se pudo ubicar '{Calle} {Altura}'", calle, altura);
            return null;
        }
    }

    private async Task<JsonDocument?> PedirAsync(string url)
    {
        using var respuesta = await _http.GetAsync(url);
        if (!respuesta.IsSuccessStatusCode) return null;

        return await JsonDocument.ParseAsync(await respuesta.Content.ReadAsStreamAsync());
    }

    private static CalleSugeridaDto? ASugerencia(JsonElement c)
    {
        var nombre = c.GetProperty("nombre").GetString();
        if (string.IsNullOrWhiteSpace(nombre)) return null;

        var departamento = c.GetProperty("departamento");
        var limites = new List<int>();
        if (c.TryGetProperty("altura", out var altura) && altura.ValueKind == JsonValueKind.Object)
            foreach (var extremo in new[] { "inicio", "fin" })
                if (altura.TryGetProperty(extremo, out var tramo) && tramo.ValueKind == JsonValueKind.Object)
                    foreach (var lado in new[] { "derecha", "izquierda" })
                        if (Entero(tramo, lado) is int n) limites.Add(n);

        return new CalleSugeridaDto
        {
            Nombre = TextoTitulo(SinCodigo(nombre)),
            DepartamentoId = departamento.GetProperty("id").GetString() ?? string.Empty,
            Departamento = departamento.GetProperty("nombre").GetString() ?? string.Empty,
            Localidad = c.GetProperty("localidad_censal").GetProperty("nombre").GetString() ?? string.Empty,
            AlturaMinima = limites.Count > 0 ? limites.Min() : null,
            AlturaMaxima = limites.Count > 0 ? limites.Max() : null
        };
    }

    private static int? Entero(JsonElement padre, string propiedad) =>
        padre.TryGetProperty(propiedad, out var v) && v.ValueKind == JsonValueKind.Number && v.TryGetInt32(out var n) ? n : null;

    // En varios partidos la cartografia antepone un codigo numerico al nombre de la calle
    // ("3158 MARMOL", "4234 DR ANGEL GALLARDO"). No es parte del nombre: confunde en la lista
    // y hace fallar la busqueda de la direccion. Se conserva si es un nombre con fecha
    // ("25 DE MAYO", "9 DE JULIO").
    private static readonly System.Text.RegularExpressions.Regex CodigoInicial =
        new(@"^\d+\s+(?!DE\b|DEL\b)(?=\p{L})", System.Text.RegularExpressions.RegexOptions.IgnoreCase | System.Text.RegularExpressions.RegexOptions.Compiled);

    private static string SinCodigo(string nombre) => CodigoInicial.Replace(nombre.Trim(), string.Empty);

    private static readonly HashSet<string> Particulas = new(StringComparer.OrdinalIgnoreCase)
        { "de", "del", "la", "las", "los", "el", "y" };

    /// <summary>
    /// "MARMOL 4072, La Matanza, Buenos Aires" -> "Marmol 4072, La Matanza, Buenos Aires".
    /// Solo la calle viene en mayusculas; el partido y la provincia ya vienen bien escritos.
    /// </summary>
    private static string ArreglarNomenclatura(string? nomenclatura)
    {
        if (string.IsNullOrWhiteSpace(nomenclatura)) return string.Empty;

        var coma = nomenclatura.IndexOf(',');
        return coma < 0 ? TextoTitulo(nomenclatura) : TextoTitulo(nomenclatura[..coma]) + nomenclatura[coma..];
    }

    /// <summary>"25 DE MAYO" -> "25 de Mayo". Los nombres de calle de Georef vienen en mayusculas.</summary>
    private static string TextoTitulo(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto)) return string.Empty;

        var palabras = texto.Trim().ToLower(CultureInfo.GetCultureInfo("es-AR")).Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select((p, i) => i > 0 && Particulas.Contains(p) ? p : char.ToUpper(p[0], CultureInfo.GetCultureInfo("es-AR")) + p[1..]);
        return string.Join(' ', palabras);
    }
}
