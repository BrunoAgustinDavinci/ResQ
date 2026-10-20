using ResQ.Application.DTOs;

namespace ResQ.Application.Interfaces;

public interface IImportacionService
{
    /// <summary>
    /// Lee la hoja de respuestas del Google Form (una fila por caso). No guarda
    /// nada: devuelve las filas interpretadas, con sus errores y advertencias,
    /// para que una persona las revise antes de crear los casos.
    /// </summary>
    ImportacionResultadoDto Leer(Stream archivo, DatosMaestrosDto maestros);
}
