namespace ResQ.Application.Interfaces;

/// <summary>MAPA-01: convierte una direccion en coordenadas para ubicarla en el mapa.</summary>
public interface IGeocodificacionService
{
    /// <summary>Null si la direccion no geocodifico o el servicio no respondio.</summary>
    Task<(double Lat, double Lng)?> GeocodificarAsync(string direccion);
}
