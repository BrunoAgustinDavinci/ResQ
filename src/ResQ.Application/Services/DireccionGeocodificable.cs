namespace ResQ.Application.Services;

/// <summary>
/// Arma el texto que se le manda al geocodificador. Va "calle altura, partido,
/// provincia, pais", sin parentesis y sin codigo postal: el CP no sirve para
/// ubicar (un CP de otro partido arrastra la busqueda a ese lugar) y los
/// parentesis confunden al buscador. Lo usan el alta/edicion del caso y la
/// busqueda en vivo del mapa del detalle, para que ubiquen siempre lo mismo.
/// </summary>
public static class DireccionGeocodificable
{
    public static string Armar(string? calle, string? altura, string partido = "San Miguel")
    {
        if (string.IsNullOrWhiteSpace(calle)) return string.Empty;

        // "S/N" no es un numero: se busca solo la calle.
        var numero = altura?.Trim() is { Length: > 0 } a && a.Any(char.IsDigit) ? $" {a}" : string.Empty;
        return $"{calle.Trim()}{numero}, {partido}, Buenos Aires, Argentina";
    }
}
