using ResQ.Application.DTOs;

namespace ResQ.Application.Interfaces;

/// <summary>
/// Lecturas de las tablas maestras que alimentan desplegables y columnas del
/// tablero. Están juntas porque son consultas de referencia sin lógica propia:
/// separarlas en un servicio por tabla sería ceremonia sin beneficio.
/// </summary>
public interface ICatalogoService
{
    /// <summary>Estados en el orden en que se muestran las columnas del tablero.</summary>
    Task<List<EstadoDto>> GetEstadosAsync();

    /// <summary>Prioridades de la más urgente a la menos urgente.</summary>
    Task<List<PrioridadDto>> GetPrioridadesAsync();

    Task<List<OpcionDto>> GetEntidadesAsync(bool soloNoGenericas = true);

    /// <summary>Usuarios en formato id + nombre completo, para asignar responsables.</summary>
    Task<List<OpcionDto>> GetUsuariosAsync();

    Task<List<GrupoConCriteriosDto>> GetGruposConCriteriosAsync();

    /// <summary>
    /// Estado marcado como inicial, con el que nace un caso nuevo. Devuelve null
    /// si ninguno está marcado, para que el llamador decida qué informar.
    /// </summary>
    Task<OpcionDto?> GetEstadoInicialAsync();
}

public class GrupoConCriteriosDto
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public List<OpcionDto> Criterios { get; set; } = new();
}

public class EstadoDto
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public int Orden { get; set; }
    public string ColorHex { get; set; } = "#8A8178";
    public string ColorBootstrap { get; set; } = "secondary";
    public bool EsInicial { get; set; }
    public bool EsFinal { get; set; }
    public bool EsArchivo { get; set; }
    public int? DiasParaAutoTransicion { get; set; }
    public int? IdEstadoDestinoAutoTransicion { get; set; }
}

public class PrioridadDto
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public int Orden { get; set; }
    public string ColorBootstrap { get; set; } = "secondary";
    public bool EsCritica { get; set; }
}
