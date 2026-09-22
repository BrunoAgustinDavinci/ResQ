namespace ResQ.Application.DTOs;

/// <summary>Un caso emparentado con otro (FAM-01), para mostrar en el detalle.</summary>
public class CasoRelacionadoDto
{
    public int Id { get; set; }
    public string NombreMenor { get; set; } = string.Empty;
    public string? NombreEstado { get; set; }
}
