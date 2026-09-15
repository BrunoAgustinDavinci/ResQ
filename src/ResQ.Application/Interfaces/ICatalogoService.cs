using ResQ.Application.DTOs;

namespace ResQ.Application.Interfaces;

/// <summary>
/// Lecturas de las tablas maestras que alimentan desplegables y columnas del
/// tablero. Están juntas porque son consultas de referencia sin lógica propia:
/// separarlas en un servicio por tabla sería ceremonia sin beneficio.
/// </summary>
public interface ICatalogoService
{
    Task<List<OpcionDto>> GetEstadosAsync();
    Task<List<OpcionDto>> GetPrioridadesAsync();
    Task<List<OpcionDto>> GetEntidadesAsync(bool soloNoGenericas = true);

    /// <summary>Usuarios en formato id + nombre completo, para asignar responsables.</summary>
    Task<List<OpcionDto>> GetUsuariosAsync();

    Task<List<GrupoConCriteriosDto>> GetGruposConCriteriosAsync();

    /// <summary>
    /// Estado con el que nace un caso nuevo. Devuelve null si no existe, para
    /// que el llamador decida qué informar en lugar de fallar acá.
    /// </summary>
    Task<OpcionDto?> GetEstadoInicialAsync();
}

public class GrupoConCriteriosDto
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public List<OpcionDto> Criterios { get; set; } = new();
}
