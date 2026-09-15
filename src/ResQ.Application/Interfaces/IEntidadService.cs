using ResQ.Application.DTOs;

namespace ResQ.Application.Interfaces;

public interface IEntidadService
{
    /// <summary>
    /// Devuelve una pagina de entidades no genericas junto con el total.
    /// Las genericas quedan afuera: son valores de sistema, no instituciones
    /// que la oficina administre.
    /// </summary>
    Task<(List<EntidadDto> Entidades, int Total)> GetPaginadoAsync(int pagina, int tamanoPagina);

    Task<EntidadDto?> GetByIdAsync(int id);
    Task<EntidadDto> CreateAsync(EntidadDto entidad);
    Task<bool> UpdateAsync(EntidadDto entidad);

    /// <summary>
    /// Elimina la entidad si no tiene casos asociados. Devuelve el motivo
    /// cuando no se puede, para poder mostrarlo en pantalla en lugar de dejar
    /// que la violacion de clave foranea llegue como error 500.
    /// </summary>
    Task<(bool Exito, string? Motivo)> DeleteAsync(int id);
}
