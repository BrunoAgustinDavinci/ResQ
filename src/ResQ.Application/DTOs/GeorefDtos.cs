namespace ResQ.Application.DTOs;

/// <summary>Una calle sugerida por el buscador de direcciones, con la zona a la que pertenece.</summary>
public class CalleSugeridaDto
{
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Codigo de Georef del partido (departamento). Sirve para ubicar el numero dentro de ese partido.</summary>
    public string DepartamentoId { get; set; } = string.Empty;
    public string Departamento { get; set; } = string.Empty;
    public string Localidad { get; set; } = string.Empty;

    /// <summary>Rango de numeros que tiene la calle en ese partido, si Georef lo informa.</summary>
    public int? AlturaMinima { get; set; }
    public int? AlturaMaxima { get; set; }

    /// <summary>"Bella Vista, San Miguel" o solo el partido si la localidad coincide con el.</summary>
    public string Zona =>
        string.IsNullOrEmpty(Localidad) || Localidad.Equals(Departamento, StringComparison.OrdinalIgnoreCase)
            ? Departamento
            : $"{Localidad}, {Departamento}";
}

/// <summary>Un punto en el mapa y la direccion normalizada que lo describe.</summary>
public class UbicacionDto
{
    public double Lat { get; set; }
    public double Lng { get; set; }
    public string Direccion { get; set; } = string.Empty;
}
