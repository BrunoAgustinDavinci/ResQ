using ClosedXML.Excel;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using ResQ.Application.DTOs;
using ResQ.Application.Interfaces;
using System.Globalization;

namespace ResQ.Application.Services;

/// <inheritdoc/>
public class ExportacionService : IExportacionService
{
    private static readonly CultureInfo Cultura = new("es-AR");
    private const string TituloReporte = "ResQ — Reporte de situaciones";
    private const string Subtitulo = "Dirección de Derechos de la Adolescencia — Municipio de San Miguel";
    private const string NotaPrivacidad =
        "Este reporte contiene únicamente datos agregados. No incluye información personal de los menores.";

    static ExportacionService()
    {
        // QuestPDF exige declarar la licencia antes de generar el primer documento.
        // La Community es gratuita para proyectos open source, organizaciones sin
        // fines de lucro y entidades con facturacion anual menor a USD 1M.
        // Se configura aca y no en Program.cs para que la dependencia de QuestPDF
        // no se filtre a la capa Web.
        QuestPDF.Settings.License = LicenseType.Community;
    }

    public byte[] GenerarExcel(ReporteResultadoDto resultado, List<FiltroAplicadoDto> filtrosAplicados)
    {
        using var workbook = new XLWorkbook();

        ArmarHojaResumen(workbook, resultado, filtrosAplicados);
        ArmarHojaConteos(workbook, "Por estado", "Estado", resultado.PorEstado, resultado.TotalCasos);
        ArmarHojaConteos(workbook, "Por prioridad", "Prioridad", resultado.PorPrioridad, resultado.TotalCasos);
        ArmarHojaConteos(workbook, "Por responsable", "Responsable", resultado.PorResponsable, resultado.TotalCasos);
        ArmarHojaMeses(workbook, resultado);

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private static void ArmarHojaResumen(
        XLWorkbook workbook, ReporteResultadoDto resultado, List<FiltroAplicadoDto> filtros)
    {
        var hoja = workbook.Worksheets.Add("Resumen");
        var fila = 1;

        hoja.Cell(fila, 1).Value = TituloReporte;
        hoja.Cell(fila, 1).Style.Font.SetBold().Font.SetFontSize(15);
        fila++;

        hoja.Cell(fila, 1).Value = Subtitulo;
        hoja.Cell(fila, 1).Style.Font.SetFontColor(XLColor.Gray);
        fila += 2;

        hoja.Cell(fila, 1).Value = "Generado el";
        hoja.Cell(fila, 2).Value = DateTime.Now.ToString("dd/MM/yyyy HH:mm", Cultura);
        fila += 2;

        hoja.Cell(fila, 1).Value = "Filtros aplicados";
        hoja.Cell(fila, 1).Style.Font.SetBold();
        fila++;

        if (filtros.Count == 0)
        {
            hoja.Cell(fila, 1).Value = "Ninguno — el reporte abarca todos los casos registrados.";
            fila++;
        }
        else
        {
            foreach (var filtro in filtros)
            {
                hoja.Cell(fila, 1).Value = filtro.Campo;
                hoja.Cell(fila, 2).Value = filtro.Valor;
                fila++;
            }
        }
        fila++;

        hoja.Cell(fila, 1).Value = "Totales";
        hoja.Cell(fila, 1).Style.Font.SetBold();
        fila++;

        foreach (var (etiqueta, valor) in TotalesParaMostrar(resultado))
        {
            hoja.Cell(fila, 1).Value = etiqueta;
            hoja.Cell(fila, 2).Value = valor;
            fila++;
        }
        fila++;

        hoja.Cell(fila, 1).Value = NotaPrivacidad;
        hoja.Cell(fila, 1).Style.Font.SetItalic().Font.SetFontColor(XLColor.Gray);

        hoja.Column(1).Width = 42;
        hoja.Column(2).Width = 28;
    }

    private static void ArmarHojaConteos(
        XLWorkbook workbook, string nombreHoja, string encabezado, List<ConteoDto> conteos, int total)
    {
        var hoja = workbook.Worksheets.Add(nombreHoja);

        hoja.Cell(1, 1).Value = encabezado;
        hoja.Cell(1, 2).Value = "Casos";
        hoja.Cell(1, 3).Value = "Porcentaje";
        hoja.Range(1, 1, 1, 3).Style.Font.SetBold();
        hoja.Range(1, 1, 1, 3).Style.Fill.SetBackgroundColor(XLColor.LightGray);

        var fila = 2;
        foreach (var conteo in conteos)
        {
            hoja.Cell(fila, 1).Value = conteo.Nombre;
            hoja.Cell(fila, 2).Value = conteo.Cantidad;
            hoja.Cell(fila, 3).Value = total > 0 ? (double)conteo.Cantidad / total : 0;
            hoja.Cell(fila, 3).Style.NumberFormat.Format = "0.0%";
            fila++;
        }

        if (conteos.Count == 0)
            hoja.Cell(fila, 1).Value = "Sin datos para los filtros aplicados.";

        hoja.Column(1).Width = 38;
        hoja.Column(2).Width = 12;
        hoja.Column(3).Width = 14;
    }

    private static void ArmarHojaMeses(XLWorkbook workbook, ReporteResultadoDto resultado)
    {
        var hoja = workbook.Worksheets.Add("Por mes");

        hoja.Cell(1, 1).Value = "Mes";
        hoja.Cell(1, 2).Value = "Casos ingresados";
        hoja.Range(1, 1, 1, 2).Style.Font.SetBold();
        hoja.Range(1, 1, 1, 2).Style.Fill.SetBackgroundColor(XLColor.LightGray);

        var fila = 2;
        foreach (var mes in resultado.PorMes)
        {
            hoja.Cell(fila, 1).Value = NombreMes(mes);
            hoja.Cell(fila, 2).Value = mes.Cantidad;
            fila++;
        }

        if (resultado.PorMes.Count == 0)
            hoja.Cell(fila, 1).Value = "Sin datos para los filtros aplicados.";

        hoja.Column(1).Width = 20;
        hoja.Column(2).Width = 18;
    }

    public byte[] GenerarPdf(ReporteResultadoDto resultado, List<FiltroAplicadoDto> filtrosAplicados)
    {
        var documento = Document.Create(contenedor =>
        {
            contenedor.Page(pagina =>
            {
                pagina.Size(PageSizes.A4);
                pagina.Margin(1.5f, Unit.Centimetre);
                pagina.DefaultTextStyle(x => x.FontSize(10));

                pagina.Header().Column(col =>
                {
                    col.Item().Text(TituloReporte).FontSize(17).Bold();
                    col.Item().Text(Subtitulo).FontSize(9).FontColor(Colors.Grey.Darken1);
                    col.Item().PaddingTop(4).Text($"Generado el {DateTime.Now.ToString("dd/MM/yyyy HH:mm", Cultura)}")
                        .FontSize(9).FontColor(Colors.Grey.Darken1);
                });

                pagina.Content().PaddingVertical(14).Column(col =>
                {
                    col.Spacing(14);

                    col.Item().Element(c => SeccionFiltros(c, filtrosAplicados));
                    col.Item().Element(c => SeccionTotales(c, resultado));

                    col.Item().Element(c => TablaConteos(c, "Distribución por estado", "Estado",
                        resultado.PorEstado, resultado.TotalCasos));
                    col.Item().Element(c => TablaConteos(c, "Distribución por prioridad", "Prioridad",
                        resultado.PorPrioridad, resultado.TotalCasos));
                    col.Item().Element(c => TablaConteos(c, "Casos por responsable", "Responsable",
                        resultado.PorResponsable, resultado.TotalCasos));
                    col.Item().Element(c => TablaMeses(c, resultado));
                });

                pagina.Footer().Column(col =>
                {
                    col.Item().Text(NotaPrivacidad).FontSize(8).Italic().FontColor(Colors.Grey.Darken1);
                    col.Item().PaddingTop(3).AlignRight().Text(x =>
                    {
                        x.CurrentPageNumber().FontSize(8);
                        x.Span(" / ").FontSize(8);
                        x.TotalPages().FontSize(8);
                    });
                });
            });
        });

        return documento.GeneratePdf();
    }

    private static void SeccionFiltros(IContainer contenedor, List<FiltroAplicadoDto> filtros)
    {
        contenedor.Background(Colors.Grey.Lighten4).Padding(10).Column(col =>
        {
            col.Item().Text("Filtros aplicados").Bold();

            if (filtros.Count == 0)
            {
                col.Item().PaddingTop(3)
                    .Text("Ninguno — el reporte abarca todos los casos registrados.")
                    .FontSize(9);
                return;
            }

            foreach (var filtro in filtros)
            {
                col.Item().PaddingTop(2).Text(x =>
                {
                    x.Span($"{filtro.Campo}: ").FontSize(9).SemiBold();
                    x.Span(filtro.Valor).FontSize(9);
                });
            }
        });
    }

    private static void SeccionTotales(IContainer contenedor, ReporteResultadoDto resultado)
    {
        contenedor.Row(fila =>
        {
            foreach (var (etiqueta, valor) in TotalesParaMostrar(resultado))
            {
                fila.RelativeItem().Border(1).BorderColor(Colors.Grey.Lighten2)
                    .Padding(8).Column(col =>
                    {
                        col.Item().Text(valor.ToString()).FontSize(18).Bold();
                        col.Item().Text(etiqueta).FontSize(8).FontColor(Colors.Grey.Darken1);
                    });
            }
        });
    }

    private static void TablaConteos(
        IContainer contenedor, string titulo, string encabezado, List<ConteoDto> conteos, int total)
    {
        contenedor.Column(col =>
        {
            col.Item().PaddingBottom(4).Text(titulo).Bold();

            if (conteos.Count == 0)
            {
                col.Item().Text("Sin datos para los filtros aplicados.")
                    .FontSize(9).FontColor(Colors.Grey.Darken1);
                return;
            }

            col.Item().Table(tabla =>
            {
                tabla.ColumnsDefinition(columnas =>
                {
                    columnas.RelativeColumn(4);
                    columnas.RelativeColumn(1);
                    columnas.RelativeColumn(1);
                });

                tabla.Header(encabezados =>
                {
                    encabezados.Cell().Element(CeldaEncabezado).Text(encabezado);
                    encabezados.Cell().Element(CeldaEncabezado).AlignRight().Text("Casos");
                    encabezados.Cell().Element(CeldaEncabezado).AlignRight().Text("%");
                });

                foreach (var conteo in conteos)
                {
                    var porcentaje = total > 0 ? Math.Round((double)conteo.Cantidad / total * 100, 1) : 0;
                    tabla.Cell().Element(Celda).Text(conteo.Nombre);
                    tabla.Cell().Element(Celda).AlignRight().Text(conteo.Cantidad.ToString());
                    tabla.Cell().Element(Celda).AlignRight().Text($"{porcentaje.ToString(Cultura)}%");
                }
            });
        });
    }

    private static void TablaMeses(IContainer contenedor, ReporteResultadoDto resultado)
    {
        contenedor.Column(col =>
        {
            col.Item().PaddingBottom(4).Text("Ingresos por mes (últimos 6 meses)").Bold();

            if (resultado.PorMes.Count == 0)
            {
                col.Item().Text("Sin datos para los filtros aplicados.")
                    .FontSize(9).FontColor(Colors.Grey.Darken1);
                return;
            }

            col.Item().Table(tabla =>
            {
                tabla.ColumnsDefinition(columnas =>
                {
                    columnas.RelativeColumn(4);
                    columnas.RelativeColumn(2);
                });

                tabla.Header(encabezados =>
                {
                    encabezados.Cell().Element(CeldaEncabezado).Text("Mes");
                    encabezados.Cell().Element(CeldaEncabezado).AlignRight().Text("Casos ingresados");
                });

                foreach (var mes in resultado.PorMes)
                {
                    tabla.Cell().Element(Celda).Text(NombreMes(mes));
                    tabla.Cell().Element(Celda).AlignRight().Text(mes.Cantidad.ToString());
                }
            });
        });
    }

    private static IContainer CeldaEncabezado(IContainer contenedor) =>
        contenedor.Background(Colors.Grey.Lighten3).PaddingVertical(4).PaddingHorizontal(6)
            .DefaultTextStyle(x => x.SemiBold().FontSize(9));

    private static IContainer Celda(IContainer contenedor) =>
        contenedor.BorderBottom(1).BorderColor(Colors.Grey.Lighten3)
            .PaddingVertical(4).PaddingHorizontal(6)
            .DefaultTextStyle(x => x.FontSize(9));

    /// <summary>
    /// Totales del encabezado: total, criticos y la cantidad en cada estado tal
    /// como esta definido en la base. Excel y PDF usan la misma lista para que
    /// los dos archivos muestren exactamente lo mismo que la pantalla.
    /// </summary>
    private static IEnumerable<(string Etiqueta, int Valor)> TotalesParaMostrar(ReporteResultadoDto resultado)
    {
        yield return ("Total de casos", resultado.TotalCasos);
        yield return ("Casos críticos", resultado.CasosCriticos);
        foreach (var estado in resultado.CasosPorEstado)
            yield return (estado.Nombre, estado.Cantidad);
    }

    private static string NombreMes(ConteoMesDto mes) =>
        new DateTime(mes.Anio, mes.Mes, 1).ToString("MMMM yyyy", Cultura);
}
