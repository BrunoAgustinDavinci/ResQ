namespace ResQ.Application.DTOs;

public class ComentarioDto
{
    public int Id { get; set; }
    public int IdUsuario { get; set; }
    public string Autor { get; set; } = string.Empty;
    public string? FotoAutor { get; set; }
    public string Texto { get; set; } = string.Empty;
    public DateTime FechaCreacion { get; set; }
    public DateTime? FechaEdicion { get; set; }
}
