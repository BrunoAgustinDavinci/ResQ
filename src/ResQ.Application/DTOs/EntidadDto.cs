namespace ResQ.Application.DTOs;

public class EntidadDto
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? Direccion { get; set; }
    public string? Telefono { get; set; }
    public string? Mail { get; set; }
    public string? SitioWeb { get; set; }
}
