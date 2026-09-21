using ResQ.Application.DTOs;

namespace ResQ.Application.Interfaces;

/// <summary>
/// ABM de las tablas maestras que antes no tenian pantalla: estados,
/// prioridades, grupos, criterios y roles. Entidades y usuarios siguen en
/// EntidadService y UsuarioService; esto no los duplica.
/// </summary>
public interface IAdministracionService
{
    Task<List<EstadoMaestroDto>> GetEstadosAsync();
    Task<ResultadoOperacionDto> GuardarEstadoAsync(EstadoMaestroDto estado);
    Task<ResultadoOperacionDto> EliminarEstadoAsync(int id);

    Task<List<PrioridadMaestroDto>> GetPrioridadesAsync();
    Task<ResultadoOperacionDto> GuardarPrioridadAsync(PrioridadMaestroDto prioridad);
    Task<ResultadoOperacionDto> EliminarPrioridadAsync(int id);

    Task<List<GrupoMaestroDto>> GetGruposAsync();
    Task<ResultadoOperacionDto> GuardarGrupoAsync(GrupoMaestroDto grupo);
    Task<ResultadoOperacionDto> EliminarGrupoAsync(int id);

    Task<List<CriterioMaestroDto>> GetCriteriosAsync();
    Task<ResultadoOperacionDto> GuardarCriterioAsync(CriterioMaestroDto criterio);
    Task<ResultadoOperacionDto> EliminarCriterioAsync(int id);

    Task<List<RolMaestroDto>> GetRolesAsync();
    Task<ResultadoOperacionDto> GuardarRolAsync(RolMaestroDto rol);
    Task<ResultadoOperacionDto> EliminarRolAsync(int id);
}
