using ClosedXML.Excel;
using ResQ.Application.DTOs;
using ResQ.Application.Interfaces;
using System.Globalization;

namespace ResQ.Application.Services;

/// <summary>
/// Plantilla e importacion de casos desde Excel.
///
/// El formato es vertical (campo en la columna A, valor en la B) en vez de una
/// tabla con un caso por fila, porque la plantilla se completa de a un caso y
/// asi se parece al formulario de pantalla, que es lo que la persona conoce.
/// </summary>
public class ImportacionService : IImportacionService
{
    private const string HojaFormulario = "Formulario";
    private const string HojaCriterios = "Criterios";
    private const string HojaAyuda = "Valores válidos";
    private const string ListaSiNo = "\"Sí,No\"";
    private const string HojaAyudaRef = "'Valores válidos'";

    private static readonly CultureInfo Cultura = new("es-AR");

    // Etiqueta que se ve en el Excel -> nombre interno del campo.
    private static readonly (string Etiqueta, string Campo)[] Campos =
    {
        ("Nombre del menor",            nameof(FormularioImportadoDto.NombreMenor)),
        ("DNI",                         nameof(FormularioImportadoDto.DNI)),
        ("Fecha de nacimiento",         nameof(FormularioImportadoDto.FechaNacimiento)),
        ("Edad",                        nameof(FormularioImportadoDto.Edad)),
        ("Calle",                       nameof(FormularioImportadoDto.Calle)),
        ("Altura",                      nameof(FormularioImportadoDto.Altura)),
        ("Código postal",               nameof(FormularioImportadoDto.CodigoPostal)),
        ("Institución educativa",       nameof(FormularioImportadoDto.InstitucionEducativa)),
        ("Nombre del solicitante",      nameof(FormularioImportadoDto.NombreSolicitante)),
        ("Email del solicitante",       nameof(FormularioImportadoDto.MailSolicitante)),
        ("Teléfono del solicitante",    nameof(FormularioImportadoDto.TelefonoSolicitante)),
        ("Institución (entidad)",       nameof(FormularioImportadoDto.EntidadId)),
        ("Prioridad",                   nameof(FormularioImportadoDto.PrioridadId)),
        ("¿Requiere mesa de articulación? (Sí/No)", nameof(FormularioImportadoDto.RequiereMesaArticulacion)),
        ("Mesa de articulación",        nameof(FormularioImportadoDto.MesaArticulacion)),
        ("Comentarios",                 nameof(FormularioImportadoDto.Comentarios))
    };

    public byte[] GenerarPlantilla(DatosMaestrosDto maestros)
    {
        using var workbook = new XLWorkbook();

        ArmarHojaFormulario(workbook, maestros);
        ArmarHojaCriterios(workbook, maestros);
        ArmarHojaAyuda(workbook, maestros);

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private static void ArmarHojaFormulario(XLWorkbook workbook, DatosMaestrosDto maestros)
    {
        var hoja = workbook.Worksheets.Add(HojaFormulario);

        hoja.Cell(1, 1).Value = "ResQ — Plantilla de carga de situación";
        hoja.Cell(1, 1).Style.Font.SetBold().Font.SetFontSize(14);

        hoja.Cell(2, 1).Value =
            "Completá la columna \"Valor\". No cambies los nombres de la columna \"Campo\" ni el orden de las hojas.";
        hoja.Cell(2, 1).Style.Font.SetFontColor(XLColor.Gray);

        hoja.Cell(4, 1).Value = "Campo";
        hoja.Cell(4, 2).Value = "Valor";
        hoja.Range(4, 1, 4, 2).Style.Font.SetBold();
        hoja.Range(4, 1, 4, 2).Style.Fill.SetBackgroundColor(XLColor.LightGray);

        var fila = 5;
        foreach (var (etiqueta, _) in Campos)
        {
            hoja.Cell(fila, 1).Value = etiqueta;
            hoja.Cell(fila, 1).Style.Font.SetBold();
            hoja.Cell(fila, 2).Style.Fill.SetBackgroundColor(XLColor.LightYellow);
            hoja.Cell(fila, 2).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            fila++;
        }

        // Desplegables en vez de texto libre: quien completa elige de la lista y
        // Excel rechaza lo que no esta. Las listas largas salen de la hoja de
        // ayuda (se mantienen sincronizadas con la base); Si/No va en linea.
        Desplegable(hoja, FilaDe(nameof(FormularioImportadoDto.EntidadId)),
            $"={HojaAyudaRef}!$A$2:$A${maestros.Entidades.Count + 1}");
        Desplegable(hoja, FilaDe(nameof(FormularioImportadoDto.PrioridadId)),
            $"={HojaAyudaRef}!$B$2:$B${maestros.Prioridades.Count + 1}");
        Desplegable(hoja, FilaDe(nameof(FormularioImportadoDto.RequiereMesaArticulacion)), ListaSiNo);

        hoja.Cell(fila + 1, 1).Value =
            "Institución, Prioridad y Mesa de articulación se eligen de la lista desplegable de cada celda.";
        hoja.Cell(fila + 1, 1).Style.Font.SetItalic().Font.SetFontColor(XLColor.Gray);

        hoja.Column(1).Width = 42;
        hoja.Column(2).Width = 46;
    }

    private static void ArmarHojaCriterios(XLWorkbook workbook, DatosMaestrosDto maestros)
    {
        var hoja = workbook.Worksheets.Add(HojaCriterios);

        hoja.Cell(1, 1).Value = "Elegí Sí en los criterios que apliquen.";
        hoja.Cell(1, 1).Style.Font.SetBold();

        hoja.Cell(3, 1).Value = "Grupo";
        hoja.Cell(3, 2).Value = "Criterio";
        hoja.Cell(3, 3).Value = "Marcar";
        hoja.Range(3, 1, 3, 3).Style.Font.SetBold();
        hoja.Range(3, 1, 3, 3).Style.Fill.SetBackgroundColor(XLColor.LightGray);

        var fila = 4;
        foreach (var criterio in maestros.Criterios.OrderBy(c => c.Grupo).ThenBy(c => c.Descripcion))
        {
            hoja.Cell(fila, 1).Value = criterio.Grupo;
            hoja.Cell(fila, 2).Value = criterio.Descripcion;
            hoja.Cell(fila, 3).Style.Fill.SetBackgroundColor(XLColor.LightYellow);
            hoja.Cell(fila, 3).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            Desplegable(hoja, fila, ListaSiNo, columna: 3);
            // El id viaja en una columna oculta: si alguien edita la descripcion,
            // el criterio se sigue reconociendo.
            hoja.Cell(fila, 4).Value = criterio.Id;
            fila++;
        }

        hoja.Column(4).Hide();
        hoja.Column(1).Width = 32;
        hoja.Column(2).Width = 60;
        hoja.Column(3).Width = 10;
    }

    private static void ArmarHojaAyuda(XLWorkbook workbook, DatosMaestrosDto maestros)
    {
        var hoja = workbook.Worksheets.Add(HojaAyuda);

        void Columna(int col, string titulo, IEnumerable<string> valores)
        {
            hoja.Cell(1, col).Value = titulo;
            hoja.Cell(1, col).Style.Font.SetBold();
            hoja.Cell(1, col).Style.Fill.SetBackgroundColor(XLColor.LightGray);

            var fila = 2;
            foreach (var valor in valores)
            {
                hoja.Cell(fila, col).Value = valor;
                fila++;
            }
            hoja.Column(col).Width = 38;
        }

        Columna(1, "Institución (entidad)", maestros.Entidades.Select(e => e.Nombre));
        Columna(2, "Prioridad", maestros.Prioridades.Select(p => p.Nombre));
    }

    /// <summary>Fila de la hoja Formulario donde queda un campo (empiezan en la 5).</summary>
    private static int FilaDe(string propiedad) =>
        5 + Array.FindIndex(Campos, c => c.Campo == propiedad);

    private static void Desplegable(IXLWorksheet hoja, int fila, string lista, int columna = 2)
    {
        var validacion = hoja.Cell(fila, columna).CreateDataValidation();
        validacion.List(lista, true);
        validacion.IgnoreBlanks = true;
        validacion.ErrorTitle = "Valor no válido";
        validacion.ErrorMessage = "Elegí una opción de la lista.";
        validacion.ShowErrorMessage = true;
    }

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
            resultado.Errores.Add("El archivo no es un Excel válido (.xlsx). Descargá la plantilla y completala.");
            return resultado;
        }

        using (workbook)
        {
            if (!workbook.Worksheets.TryGetWorksheet(HojaFormulario, out var hoja))
            {
                resultado.Errores.Add(
                    $"El archivo no tiene la hoja \"{HojaFormulario}\". Usá la plantilla descargable, sin renombrar las hojas.");
                return resultado;
            }

            var valores = LeerParesCampoValor(hoja);
            if (valores.Count == 0)
            {
                resultado.Errores.Add("La plantilla está vacía: no se completó ningún campo.");
                return resultado;
            }

            resultado.Datos = MapearCampos(valores, maestros, resultado);
            resultado.Datos.CriteriosSeleccionados = LeerCriterios(workbook, maestros, resultado);
            resultado.Exito = resultado.Errores.Count == 0;
        }

        return resultado;
    }

    private static Dictionary<string, string> LeerParesCampoValor(IXLWorksheet hoja)
    {
        var etiquetasConocidas = Campos.ToDictionary(c => Normalizar(c.Etiqueta), c => c.Campo);
        var valores = new Dictionary<string, string>();

        var usado = hoja.RangeUsed();
        if (usado is null) return valores;

        foreach (var fila in usado.Rows())
        {
            var etiqueta = Normalizar(fila.Cell(1).GetFormattedString());
            if (!etiquetasConocidas.TryGetValue(etiqueta, out var campo)) continue;

            var valor = fila.Cell(2).GetFormattedString().Trim();
            if (!string.IsNullOrWhiteSpace(valor))
                valores[campo] = valor;
        }

        return valores;
    }

    private static FormularioImportadoDto MapearCampos(
        Dictionary<string, string> valores, DatosMaestrosDto maestros, ImportacionResultadoDto resultado)
    {
        string? Texto(string campo) => valores.TryGetValue(campo, out var v) ? v : null;

        var datos = new FormularioImportadoDto
        {
            NombreMenor = Texto(nameof(FormularioImportadoDto.NombreMenor)),
            DNI = Texto(nameof(FormularioImportadoDto.DNI)),
            Calle = Texto(nameof(FormularioImportadoDto.Calle)),
            Altura = Texto(nameof(FormularioImportadoDto.Altura)),
            CodigoPostal = Texto(nameof(FormularioImportadoDto.CodigoPostal)),
            InstitucionEducativa = Texto(nameof(FormularioImportadoDto.InstitucionEducativa)),
            NombreSolicitante = Texto(nameof(FormularioImportadoDto.NombreSolicitante)),
            MailSolicitante = Texto(nameof(FormularioImportadoDto.MailSolicitante)),
            TelefonoSolicitante = Texto(nameof(FormularioImportadoDto.TelefonoSolicitante)),
            MesaArticulacion = Texto(nameof(FormularioImportadoDto.MesaArticulacion)),
            Comentarios = Texto(nameof(FormularioImportadoDto.Comentarios))
        };

        var fechaTexto = Texto(nameof(FormularioImportadoDto.FechaNacimiento));
        if (fechaTexto is not null)
        {
            if (TryParsearFecha(fechaTexto, out var fecha))
                datos.FechaNacimiento = fecha.ToString("yyyy-MM-dd");
            else
                resultado.Advertencias.Add($"No se entendió la fecha de nacimiento \"{fechaTexto}\"; quedó vacía.");
        }

        var edadTexto = Texto(nameof(FormularioImportadoDto.Edad));
        if (edadTexto is not null)
        {
            if (int.TryParse(edadTexto, out var edad))
                datos.Edad = edad;
            else
                resultado.Advertencias.Add($"No se entendió la edad \"{edadTexto}\"; quedó vacía.");
        }

        var mesaTexto = Texto(nameof(FormularioImportadoDto.RequiereMesaArticulacion));
        datos.RequiereMesaArticulacion = EsAfirmativo(mesaTexto);

        var entidadTexto = Texto(nameof(FormularioImportadoDto.EntidadId));
        if (entidadTexto is not null)
        {
            var entidad = BuscarPorNombre(maestros.Entidades, entidadTexto);
            if (entidad is not null) datos.EntidadId = entidad.Id;
            else resultado.Advertencias.Add($"La institución \"{entidadTexto}\" no está en la lista; quedó sin seleccionar.");
        }

        var prioridadTexto = Texto(nameof(FormularioImportadoDto.PrioridadId));
        if (prioridadTexto is not null)
        {
            var prioridad = BuscarPorNombre(maestros.Prioridades, prioridadTexto);
            if (prioridad is not null) datos.PrioridadId = prioridad.Id;
            else resultado.Advertencias.Add($"La prioridad \"{prioridadTexto}\" no está en la lista; quedó sin seleccionar.");
        }

        return datos;
    }

    private static List<int> LeerCriterios(
        XLWorkbook workbook, DatosMaestrosDto maestros, ImportacionResultadoDto resultado)
    {
        var seleccionados = new List<int>();

        if (!workbook.Worksheets.TryGetWorksheet(HojaCriterios, out var hoja))
        {
            resultado.Advertencias.Add(
                $"El archivo no tiene la hoja \"{HojaCriterios}\"; no se importó ningún criterio.");
            return seleccionados;
        }

        var usado = hoja.RangeUsed();
        if (usado is null) return seleccionados;

        var porDescripcion = maestros.Criterios
            .GroupBy(c => Normalizar(c.Descripcion))
            .ToDictionary(g => g.Key, g => g.First().Id);

        foreach (var fila in usado.Rows())
        {
            // "Sí" es lo que ofrece el desplegable; la X sigue valiendo para
            // plantillas descargadas antes de que existiera.
            if (!EsAfirmativo(fila.Cell(3).GetFormattedString().Trim())) continue;

            // Primero el id de la columna oculta; si no esta, se cae a la descripcion.
            var idTexto = fila.Cell(4).GetFormattedString().Trim();
            if (int.TryParse(idTexto, out var id) && maestros.Criterios.Any(c => c.Id == id))
            {
                seleccionados.Add(id);
                continue;
            }

            var descripcion = Normalizar(fila.Cell(2).GetFormattedString());
            if (porDescripcion.TryGetValue(descripcion, out var idPorTexto))
                seleccionados.Add(idPorTexto);
            else if (!string.IsNullOrWhiteSpace(descripcion))
                resultado.Advertencias.Add($"El criterio marcado \"{fila.Cell(2).GetFormattedString()}\" no se reconoció.");
        }

        return seleccionados.Distinct().ToList();
    }

    private static OpcionDto? BuscarPorNombre(List<OpcionDto> opciones, string texto)
    {
        var buscado = Normalizar(texto);
        return opciones.FirstOrDefault(o => Normalizar(o.Nombre) == buscado);
    }

    private static bool EsAfirmativo(string? texto) =>
        texto is not null && Normalizar(texto) is "si" or "s" or "true" or "1" or "x";

    private static bool TryParsearFecha(string texto, out DateTime fecha)
    {
        string[] formatos = { "dd/MM/yyyy", "d/M/yyyy", "yyyy-MM-dd", "dd-MM-yyyy" };
        return DateTime.TryParseExact(texto, formatos, Cultura, DateTimeStyles.None, out fecha)
            || DateTime.TryParse(texto, Cultura, DateTimeStyles.None, out fecha);
    }

    /// <summary>
    /// Compara sin distinguir mayusculas, acentos ni espacios de mas: quien
    /// completa la plantilla escribe a mano y no tiene por que clavar el texto exacto.
    /// </summary>
    private static string Normalizar(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto)) return string.Empty;

        var descompuesto = texto.Trim().ToLowerInvariant().Normalize(System.Text.NormalizationForm.FormD);
        var sinAcentos = new string(descompuesto
            .Where(c => System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c)
                        != System.Globalization.UnicodeCategory.NonSpacingMark)
            .ToArray());

        return string.Join(" ", sinAcentos.Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }
}
