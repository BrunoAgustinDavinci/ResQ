using System.ComponentModel.DataAnnotations;
using System.Text.RegularExpressions;
using ResQ.Application.DTOs;

namespace ResQ.Web.Models;

/// <summary>
/// Aplica a cada fila importada las mismas reglas que el alta por pantalla
/// (ReglasFormulario), porque el importador crea los casos sin pasar por el
/// formulario y el servidor no puede dar por buena una fila solo porque vino
/// de un Excel.
/// </summary>
public static class ValidacionImportacion
{
    /// <summary>Si el Excel no trae codigo postal: el de San Miguel centro, se corrige desde el detalle.</summary>
    public const string CodigoPostalPorDefecto = "1663";

    public static void Validar(FilaImportadaDto f)
    {
        void Error(string mensaje) => f.Errores.Add(mensaje);

        if (f.NombreMenor.Length == 0) Error("Falta el nombre del menor.");
        else if (f.NombreMenor.Length > 100) Error("El nombre del menor supera los 100 caracteres.");

        if (f.DNI.Length == 0) Error("Falta el DNI.");
        else if (!Regex.IsMatch(f.DNI, ReglasFormulario.Dni)) Error(ReglasFormulario.DniMensaje);

        if (f.FechaNacimiento is DateTime nacimiento)
        {
            if (nacimiento.Date > DateTime.Today)
                Error("La fecha de nacimiento es futura.");
            else if (nacimiento.Date <= DateTime.Today.AddYears(-(ReglasFormulario.EdadMaxima + 1)))
                Error($"La persona debe ser menor de {ReglasFormulario.EdadMaxima + 1} años.");
        }

        if (f.Calle is { Length: > 100 }) Error("La calle supera los 100 caracteres.");

        if (f.Altura is { Length: > 0 } && !Regex.IsMatch(f.Altura, ReglasFormulario.Altura))
            Error(ReglasFormulario.AlturaMensaje);

        if (f.CodigoPostal is not null && !Regex.IsMatch(f.CodigoPostal, ReglasFormulario.CodigoPostal))
            Error(ReglasFormulario.CodigoPostalMensaje);

        if (f.NombreSolicitante.Length == 0) Error("Falta el nombre del solicitante.");
        else if (f.NombreSolicitante.Length > 100) Error("El nombre del solicitante supera los 100 caracteres.");

        if (f.MailSolicitante.Length == 0) Error("Falta el correo del solicitante.");
        else if (f.MailSolicitante.Length > 100 || !new EmailAddressAttribute().IsValid(f.MailSolicitante))
            Error("El correo del solicitante no es válido.");

        if (f.TelefonoSolicitante.Length == 0) Error("Falta el teléfono del solicitante.");
        else if (!Regex.IsMatch(f.TelefonoSolicitante, ReglasFormulario.Telefono)) Error(ReglasFormulario.TelefonoMensaje);

        if (f.Comentarios is { Length: > 4000 }) Error("Los comentarios superan los 4000 caracteres.");
    }
}
