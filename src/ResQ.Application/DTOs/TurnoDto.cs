namespace ResQ.Application.DTOs;

public class TurnoDto
{
    public int Id { get; set; }
    public int IdFormulario { get; set; }
    public string Tipo { get; set; } = string.Empty;
    public DateTime FechaHora { get; set; }
    public string? Lugar { get; set; }
    public string? Nota { get; set; }
    public string Estado { get; set; } = "Pendiente";

    // Solo lectura, para las pantallas.
    public string Autor { get; set; } = string.Empty;
    public string NombreMenor { get; set; } = string.Empty;
    public int IdUsuarioResponsable { get; set; }
    public bool EsPasado => FechaHora < DateTime.Now;
}
