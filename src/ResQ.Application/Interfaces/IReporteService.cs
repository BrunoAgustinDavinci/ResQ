using ResQ.Application.DTOs;

namespace ResQ.Application.Interfaces;

public interface IReporteService
{
    Task<ReporteResultadoDto> GenerarAsync(ReporteFiltroDto filtro);
    Task<OpcionesFiltroDto> GetOpcionesFiltroAsync();
}
