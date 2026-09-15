using ResQ.Application.DTOs;

namespace ResQ.Application.Interfaces;

public interface IImportacionService
{
    /// <summary>Genera el Excel vacio que se completa fuera del sistema.</summary>
    byte[] GenerarPlantilla(DatosMaestrosDto maestros);

    /// <summary>
    /// Lee un Excel con el formato de la plantilla. No guarda nada: devuelve los
    /// datos para volcarlos en el formulario de pantalla, donde una persona los
    /// revisa y recien ahi se validan y guardan.
    /// </summary>
    ImportacionResultadoDto Leer(Stream archivo, DatosMaestrosDto maestros);
}
