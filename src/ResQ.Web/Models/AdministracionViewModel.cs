using ResQ.Application.DTOs;

namespace ResQ.Web.Models;

public class AdministracionViewModel
{
    /// <summary>Solapa abierta: usuarias, entidades, estados, prioridades, grupos, criterios o roles.</summary>
    public string Tab { get; set; } = "usuarias";

    public List<UsuarioDto> Usuarias { get; set; } = new();
    public List<EntidadDto> Entidades { get; set; } = new();
    public List<EstadoMaestroDto> Estados { get; set; } = new();
    public List<PrioridadMaestroDto> Prioridades { get; set; } = new();
    public List<GrupoMaestroDto> Grupos { get; set; } = new();
    public List<CriterioMaestroDto> Criterios { get; set; } = new();
    public List<RolMaestroDto> Roles { get; set; } = new();
}
