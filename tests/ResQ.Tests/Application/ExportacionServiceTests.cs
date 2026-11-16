using ClosedXML.Excel;
using ResQ.Application.DTOs;
using ResQ.Application.Services;

namespace ResQ.Tests.Application;

public class ExportacionServiceTests
{
    private readonly ExportacionService _sut = new();

    private static ReporteResultadoDto ResultadoDeEjemplo() => new()
    {
        TotalCasos = 8,
        CasosCriticos = 1,
        CasosPorEstado = new()
        {
            new ConteoDto { Nombre = "Sin Asignación", Cantidad = 3, Color = "secondary" },
            new ConteoDto { Nombre = "En Progreso", Cantidad = 2, Color = "primary" },
            new ConteoDto { Nombre = "Demorado", Cantidad = 2, Color = "danger" },
            new ConteoDto { Nombre = "Terminado", Cantidad = 1, Color = "success" }
        },
        PorEstado = new()
        {
            new ConteoDto { Nombre = "Sin Asignación", Cantidad = 3 },
            new ConteoDto { Nombre = "Terminado", Cantidad = 1 }
        },
        PorPrioridad = new() { new ConteoDto { Nombre = "Alto", Cantidad = 3 } },
        PorResponsable = new() { new ConteoDto { Nombre = "María González", Cantidad = 3 } },
        PorMes = new() { new ConteoMesDto { Anio = 2026, Mes = 3, Cantidad = 5 } }
    };

    private static List<FiltroAplicadoDto> FiltrosDeEjemplo() => new()
    {
        new FiltroAplicadoDto { Campo = "Zona (código postal)", Valor = "1704" },
        new FiltroAplicadoDto { Campo = "Edad", Valor = "entre 5 y 10 años" }
    };

    [Fact]
    public void GenerarExcel_produce_un_xlsx_que_se_puede_volver_a_abrir()
    {
        var bytes = _sut.GenerarExcel(ResultadoDeEjemplo(), FiltrosDeEjemplo());

        Assert.NotEmpty(bytes);

        using var stream = new MemoryStream(bytes);
        using var workbook = new XLWorkbook(stream); // si el archivo no es valido, revienta aca
        Assert.Contains("Resumen", workbook.Worksheets.Select(w => w.Name));
    }

    [Fact]
    public void GenerarExcel_arma_una_hoja_por_cada_agrupacion()
    {
        var bytes = _sut.GenerarExcel(ResultadoDeEjemplo(), FiltrosDeEjemplo());

        using var stream = new MemoryStream(bytes);
        using var workbook = new XLWorkbook(stream);
        var hojas = workbook.Worksheets.Select(w => w.Name).ToList();

        Assert.Equal(
            new[] { "Resumen", "Por estado", "Por prioridad", "Por responsable", "Grupos y criterios", "Por mes" },
            hojas);
    }

    [Fact]
    public void GenerarExcel_vuelca_los_totales_y_los_conteos()
    {
        var bytes = _sut.GenerarExcel(ResultadoDeEjemplo(), FiltrosDeEjemplo());

        using var stream = new MemoryStream(bytes);
        using var workbook = new XLWorkbook(stream);

        var resumen = workbook.Worksheet("Resumen").RangeUsed()!.Cells()
            .Select(c => c.GetFormattedString()).ToList();
        Assert.Contains("Total de casos", resumen);
        Assert.Contains("8", resumen);

        var porEstado = workbook.Worksheet("Por estado").RangeUsed()!.Cells()
            .Select(c => c.GetFormattedString()).ToList();
        Assert.Contains("Sin Asignación", porEstado);
        Assert.Contains("3", porEstado);
    }

    [Fact]
    public void GenerarExcel_deja_constancia_de_los_filtros_aplicados()
    {
        // El archivo tiene que decir sobre que recorte de datos se genero, o los
        // numeros pierden sentido cuando alguien lo abre dos semanas despues.
        var bytes = _sut.GenerarExcel(ResultadoDeEjemplo(), FiltrosDeEjemplo());

        using var stream = new MemoryStream(bytes);
        using var workbook = new XLWorkbook(stream);
        var resumen = workbook.Worksheet("Resumen").RangeUsed()!.Cells()
            .Select(c => c.GetFormattedString()).ToList();

        Assert.Contains("Zona (código postal)", resumen);
        Assert.Contains("1704", resumen);
        Assert.Contains("entre 5 y 10 años", resumen);
    }

    [Fact]
    public void GenerarExcel_sin_filtros_lo_aclara_explicitamente()
    {
        var bytes = _sut.GenerarExcel(ResultadoDeEjemplo(), new List<FiltroAplicadoDto>());

        using var stream = new MemoryStream(bytes);
        using var workbook = new XLWorkbook(stream);
        var resumen = string.Join(" ", workbook.Worksheet("Resumen").RangeUsed()!.Cells()
            .Select(c => c.GetFormattedString()));

        Assert.Contains("Ninguno", resumen);
    }

    [Fact]
    public void GenerarExcel_con_resultado_vacio_no_revienta()
    {
        var vacio = new ReporteResultadoDto();

        var bytes = _sut.GenerarExcel(vacio, FiltrosDeEjemplo());

        using var stream = new MemoryStream(bytes);
        using var workbook = new XLWorkbook(stream);
        var porEstado = string.Join(" ", workbook.Worksheet("Por estado").RangeUsed()!.Cells()
            .Select(c => c.GetFormattedString()));
        Assert.Contains("Sin datos", porEstado);
    }

    [Fact]
    public void GenerarPdf_produce_un_archivo_pdf_valido()
    {
        var bytes = _sut.GenerarPdf(ResultadoDeEjemplo(), FiltrosDeEjemplo());

        Assert.NotEmpty(bytes);
        // Todo PDF arranca con la firma "%PDF-"
        Assert.Equal("%PDF-", System.Text.Encoding.ASCII.GetString(bytes, 0, 5));
    }

    [Fact]
    public void GenerarPdf_con_resultado_vacio_no_revienta()
    {
        var bytes = _sut.GenerarPdf(new ReporteResultadoDto(), new List<FiltroAplicadoDto>());

        Assert.NotEmpty(bytes);
        Assert.Equal("%PDF-", System.Text.Encoding.ASCII.GetString(bytes, 0, 5));
    }

    [Fact]
    public void Los_archivos_exportados_no_contienen_datos_personales()
    {
        // Barrera explicita de la decision tomada: el export lleva solo datos
        // agregados. Si alguien agrega un listado de casos con DNI o nombre del
        // menor, este test tiene que fallar y obligar a revisar la decision.
        var resultado = ResultadoDeEjemplo();
        var filtros = FiltrosDeEjemplo();

        var excel = System.Text.Encoding.UTF8.GetString(_sut.GenerarExcel(resultado, filtros));
        var pdf = System.Text.Encoding.UTF8.GetString(_sut.GenerarPdf(resultado, filtros));

        foreach (var etiquetaSensible in new[] { "DNI", "Nombre del menor", "Domicilio" })
        {
            Assert.DoesNotContain(etiquetaSensible, excel, StringComparison.OrdinalIgnoreCase);
            Assert.DoesNotContain(etiquetaSensible, pdf, StringComparison.OrdinalIgnoreCase);
        }
    }
}
