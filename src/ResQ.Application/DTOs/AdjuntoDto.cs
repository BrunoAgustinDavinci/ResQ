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

    /// <summary>Caso y descripcion afectados, para dejar constancia en el historial.</summary>
    public int IdFormulario { get; set; }
    public string? Descripcion { get; set; }

    /// <summary>Edicion de un turno: que campos cambiaron (campo, antes, despues), para el historial.</summary>
    public List<(string Campo, string? Antes, string? Despues)> Cambios { get; set; } = new();

    /// <summary>Importación: posiciones (en la lista enviada) de los casos que se saltearon por DNI repetido.</summary>
    public List<int> IndicesOmitidos { get; set; } = new();

    public static ResultadoOperacionDto Ok() => new() { Exito = true };
    public static ResultadoOperacionDto Error(string motivo) => new() { Exito = false, Motivo = motivo };
}
