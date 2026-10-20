using System.Globalization;
using System.Text.RegularExpressions;
using ClosedXML.Excel;
using ResQ.Application.DTOs;
using ResQ.Application.Interfaces;

namespace ResQ.Application.Services;

/// <summary>
/// Lee la hoja de respuestas del Google Form de la DDA: una fila por caso,
/// con los encabezados del formulario. Los encabezados se buscan por palabras
/// clave y no por texto exacto, para tolerar que alguien retoque el wording
/// del form (el asterisco de obligatorio, un salto de linea, etc.).
/// </summary>
public class ImportacionService : IImportacionService
{
    private static readonly CultureInfo Cultura = new("es-AR");

    // Calle y altura salen del domicilio de texto libre: el ultimo token es la
    // altura (numero de hasta 5 cifras, o S/N) y lo anterior es la calle.
    private static readonly Regex Domicilio = new(
        @"^(?<calle>.+?)[\s,]+(?<altura>\d{1,5}|[Ss]/?[Nn])\s*$", RegexOptions.Compiled);

    public ImportacionResultadoDto Leer(Stream archivo, DatosMaestrosDto maestros)
    {
        var resultado = new ImportacionResultadoDto();

        XLWorkbook workbook;
        try
        {
            workbook = new XLWorkbook(archivo);
        }
        catch (Exception)
        {
            resultado.Errores.Add("El archivo no es un Excel válido (.xlsx). Descargá la hoja de respuestas del Google Form como Excel.");
            return resultado;
        }

        using (workbook)
        {
            var hoja = workbook.Worksheets.FirstOrDefault();
            var usado = hoja?.RangeUsed();
            if (hoja is null || usado is null)
            {
                resultado.Errores.Add("El archivo está vacío.");
                return resultado;
            }

            var filaEncabezado = usado.FirstRow().RowNumber();
            var encabezados = usado.FirstRow().Cells()
                .ToDictionary(c => c.Address.ColumnNumber, c => Normalizar(c.GetFormattedString()));

            int? Columna(params string[] palabras) => encabezados
                .Where(e => palabras.All(p => e.Value.Contains(p)))
                .Select(e => (int?)e.Key)
                .FirstOrDefault();

            var cMarca = Columna("marca temporal");
            var cCorreo = Columna("correo");
            var cMenor = Columna("nombre", "nino");
            var cDni = Columna("dni");
            var cNacimiento = Columna("nacimiento");
            var cDomicilio = Columna("domicilio");
            var cEscuela = Columna("escuela");
            var cComentarios = Columna("comentarios");
            var cMesa = Columna("mesa de articulacion");
            var cArea = Columna("area que solicita");
            var cSolicitante = Columna("nombre", "solicitante");
            var cTelefono = Columna("telefono");
            var columnasGrupo = encabezados.Where(e => e.Value.StartsWith("grupo")).Select(e => e.Key).ToList();

            var faltantes = new List<string>();
            if (cMenor is null) faltantes.Add("Apellido y Nombre del niño/a");
            if (cDni is null) faltantes.Add("DNI");
            if (cNacimiento is null) faltantes.Add("Fecha de Nacimiento");
            if (cDomicilio is null) faltantes.Add("Domicilio");
            if (cSolicitante is null) faltantes.Add("Apellido y nombre del/la solicitante");
            if (cTelefono is null) faltantes.Add("Teléfono de contacto");
            if (cCorreo is null) faltantes.Add("Correo");
            if (faltantes.Count > 0)
            {
                resultado.Errores.Add(
                    "No se encontraron las columnas: " + string.Join(", ", faltantes) +
                    ". ¿Es la hoja de respuestas del Google Form?");
                return resultado;
            }

            string Texto(int fila, int? columna) =>
                columna is null ? string.Empty : TextoDe(hoja.Cell(fila, columna.Value));

            var dnisVistos = new HashSet<string>();

            for (var fila = filaEncabezado + 1; fila <= usado.LastRow().RowNumber(); fila++)
            {
                var caso = new FilaImportadaDto
                {
                    Fila = fila,
                    NombreMenor = Texto(fila, cMenor),
                    DNI = Texto(fila, cDni),
                    NombreSolicitante = Texto(fila, cSolicitante),
                    MailSolicitante = Texto(fila, cCorreo),
                    TelefonoSolicitante = Texto(fila, cTelefono)
                };

                // Una fila sin menor ni DNI ni solicitante es una fila en blanco.
                if (caso.NombreMenor.Length == 0 && caso.DNI.Length == 0 && caso.NombreSolicitante.Length == 0)
                    continue;

                if (cMarca is not null && FechaDe(hoja.Cell(fila, cMarca.Value)) is DateTime marca)
                    caso.FechaCarga = marca;

                if (FechaDe(hoja.Cell(fila, cNacimiento!.Value)) is DateTime nacimiento)
                {
                    caso.FechaNacimiento = nacimiento;
                    caso.Edad = EdadA(nacimiento, DateTime.Today);
                }
                else
                {
                    caso.Errores.Add("Falta la fecha de nacimiento o no se entiende.");
                }

                var domicilio = Texto(fila, cDomicilio);
                var coincidencia = Domicilio.Match(domicilio);
                if (coincidencia.Success)
                {
                    caso.Calle = coincidencia.Groups["calle"].Value.Trim();
                    caso.Altura = coincidencia.Groups["altura"].Value;
                }
                else
                {
                    caso.Errores.Add(domicilio.Length == 0
                        ? "Falta el domicilio."
                        : $"No se pudo separar calle y número del domicilio \"{domicilio}\".");
                }

                AsignarEntidad(caso, Texto(fila, cArea), maestros);
                AsignarCriterios(caso, columnasGrupo.Select(c => Texto(fila, c)), maestros);

                var jardin = Texto(fila, cEscuela);
                var comentarios = Texto(fila, cComentarios);
                var partes = new List<string>();
                if (jardin.Length > 0) partes.Add($"Jardín / Escuela: {jardin}");
                if (comentarios.Length > 0) partes.Add(comentarios);
                caso.Comentarios = partes.Count > 0 ? string.Join("\n\n", partes) : null;

                if (EsAfirmativo(Texto(fila, cMesa))) caso.MesaArticulacion = "A definir";

                var dniNormalizado = new string(caso.DNI.Where(char.IsDigit).ToArray());
                if (dniNormalizado.Length > 0 && !dnisVistos.Add(dniNormalizado))
                {
                    caso.DniDuplicado = true;
                    caso.Advertencias.Add("El DNI está repetido en este mismo archivo.");
                }

                resultado.Filas.Add(caso);
            }

            if (resultado.Filas.Count == 0)
            {
                resultado.Errores.Add("El archivo no tiene ningún caso cargado.");
                return resultado;
            }

            resultado.Exito = true;
        }

        return resultado;
    }

    private static void AsignarEntidad(FilaImportadaDto caso, string area, DatosMaestrosDto maestros)
    {
        var buscada = Normalizar(area);
        var candidatas = buscada.Length == 0
            ? new List<OpcionDto>()
            : maestros.Entidades.Where(e => Normalizar(e.Nombre) == buscada).ToList();

        // "Escuela Primaria" sin numero: si hay una sola entidad que la contiene, es esa.
        if (candidatas.Count == 0 && buscada.Length > 0)
            candidatas = maestros.Entidades.Where(e => Normalizar(e.Nombre).Contains(buscada)).ToList();

        if (candidatas.Count == 1)
        {
            caso.EntidadId = candidatas[0].Id;
            caso.NombreEntidad = candidatas[0].Nombre;
            return;
        }

        if (maestros.EntidadGenericaId is int generica)
        {
            caso.EntidadId = generica;
            caso.NombreEntidad = "Entidad Genérica";
            caso.Advertencias.Add(buscada.Length == 0
                ? "No indica el área que solicita: quedó con la entidad genérica."
                : candidatas.Count == 0
                    ? $"El área \"{area}\" no coincide con ninguna entidad: quedó con la entidad genérica."
                    : $"El área \"{area}\" coincide con varias entidades: quedó con la entidad genérica.");
        }
        else
        {
            caso.Errores.Add($"El área \"{area}\" no coincide con ninguna entidad y no hay una entidad genérica.");
        }
    }

    /// <summary>
    /// Reconoce en el texto de cada columna de grupo los criterios de la base.
    /// No se parte por comas: hay criterios que tienen comas adentro. Se busca
    /// cada descripcion (la mas larga primero, para que una no "robe" el texto
    /// de otra que la contiene) y se tacha lo encontrado; lo que sobra se avisa.
    /// </summary>
    private static void AsignarCriterios(
        FilaImportadaDto caso, IEnumerable<string> textosPorGrupo, DatosMaestrosDto maestros)
    {
        var ordenados = maestros.Criterios
            .Select(c => (Criterio: c, Texto: Normalizar(c.Descripcion)))
            .Where(c => c.Texto.Length > 0)
            .OrderByDescending(c => c.Texto.Length)
            .ToList();

        foreach (var celda in textosPorGrupo)
        {
            var resto = Normalizar(celda);
            foreach (var (criterio, texto) in ordenados)
            {
                var posicion = resto.IndexOf(texto, StringComparison.Ordinal);
                if (posicion < 0) continue;

                caso.CriteriosSeleccionados.Add(criterio.Id);
                resto = resto.Remove(posicion, texto.Length).Insert(posicion, " ");
            }

            if (resto.Any(char.IsLetterOrDigit))
                caso.Advertencias.Add($"Criterio no reconocido: \"{resto.Trim(' ', ',', '.', ';')}\".");
        }

        caso.CriteriosSeleccionados = caso.CriteriosSeleccionados.Distinct().ToList();
    }

    private static string TextoDe(IXLCell celda)
    {
        // Un numero entero (DNI, telefono) viene como 80569754.0: se lee sin decimales.
        if (celda.DataType == XLDataType.Number && celda.GetDouble() is var n && n == Math.Floor(n))
            return ((long)n).ToString(CultureInfo.InvariantCulture);

        return celda.GetFormattedString().Trim();
    }

    private static DateTime? FechaDe(IXLCell celda)
    {
        if (celda.DataType == XLDataType.DateTime) return celda.GetDateTime();

        var texto = celda.GetFormattedString().Trim();
        string[] formatos = { "dd/MM/yyyy", "d/M/yyyy", "dd/MM/yyyy HH:mm:ss", "d/M/yyyy H:mm:ss", "yyyy-MM-dd", "dd-MM-yyyy" };
        return DateTime.TryParseExact(texto, formatos, Cultura, DateTimeStyles.None, out var fecha) ? fecha : null;
    }

    private static int EdadA(DateTime nacimiento, DateTime hoy)
    {
        var edad = hoy.Year - nacimiento.Year;
        if (nacimiento.Date > hoy.AddYears(-edad)) edad--;
        return edad;
    }

    private static bool EsAfirmativo(string texto) => Normalizar(texto) is "si" or "s" or "true" or "1" or "x";

    /// <summary>
    /// Compara sin distinguir mayusculas, acentos ni espacios de mas: lo que
    /// se escribe a mano en un form no tiene por que clavar el texto exacto.
    /// </summary>
    private static string Normalizar(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto)) return string.Empty;

        var descompuesto = texto.Trim().ToLowerInvariant().Normalize(System.Text.NormalizationForm.FormD);
        var sinAcentos = new string(descompuesto
            .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            .ToArray());

        return string.Join(" ", sinAcentos.Split(new[] { ' ', '\n', '\r', '\t' }, StringSplitOptions.RemoveEmptyEntries));
    }
}
