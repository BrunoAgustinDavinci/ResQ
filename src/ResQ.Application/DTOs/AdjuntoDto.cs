namespace ResQ.Application.DTOs;

public class AdjuntoDto
{
    public int Id { get; set; }
    public int IdFormulario { get; set; }
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Ruta web relativa, servible desde wwwroot (ej. /uploads/9/informe.pdf).</summary>
    public string Ruta { get; set; } = string.Empty;
}

public class ResultadoOperacionDto
{
    public bool Exito { get; set; }
    public string? Motivo { get; set; }

    public static ResultadoOperacionDto Ok() => new() { Exito = true };
    public static ResultadoOperacionDto Error(string motivo) => new() { Exito = false, Motivo = motivo };
}
