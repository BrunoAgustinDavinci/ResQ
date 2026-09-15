using ResQ.Application.DTOs;

namespace ResQ.Application.Interfaces;

/// <summary>
/// Genera los archivos descargables del reporte.
///
/// Por decision de manejo de datos, estos archivos contienen UNICAMENTE
/// estadisticas agregadas: ningun dato personal de los menores (DNI, nombre,
/// domicilio) sale del sistema por esta via. Un archivo exportado deja de
/// estar protegido por la encriptacion y los permisos de la aplicacion.
/// </summary>
public interface IExportacionService
{
    byte[] GenerarExcel(ReporteResultadoDto resultado, List<FiltroAplicadoDto> filtrosAplicados);
    byte[] GenerarPdf(ReporteResultadoDto resultado, List<FiltroAplicadoDto> filtrosAplicados);
}
