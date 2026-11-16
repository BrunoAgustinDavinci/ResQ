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
    private const string Subtitulo = "Dirección de Articulación de San Miguel — Municipio de San Miguel";
    private const string Verde = "#17322F";
    private const string Terracota = "#B4552E";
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
        ArmarHojaGrupos(workbook, resultado);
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
        EstiloEncabezado(hoja.Range(1, 1, 1, 3));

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
        else
            hoja.Range(1, 1, fila - 1, 3).SetAutoFilter();

        hoja.SheetView.FreezeRows(1);
        hoja.Column(1).Width = 38;
        hoja.Column(2).Width = 12;
        hoja.Column(3).Width = 14;
    }

    private static void ArmarHojaGrupos(XLWorkbook workbook, ReporteResultadoDto resultado)
    {
        var hoja = workbook.Worksheets.Add("Grupos y criterios");

        hoja.Cell(1, 1).Value = "Grupo";
        hoja.Cell(1, 2).Value = "Criterio";
        hoja.Cell(1, 3).Value = "Casos";
        hoja.Cell(1, 4).Value = "Porcentaje";
        EstiloEncabezado(hoja.Range(1, 1, 1, 4));

        var fila = 2;
        foreach (var grupo in resultado.PorGrupo)
            foreach (var criterio in grupo.Criterios)
            {
                hoja.Cell(fila, 1).Value = grupo.Nombre;
                hoja.Cell(fila, 2).Value = criterio.Nombre;
                hoja.Cell(fila, 3).Value = criterio.Cantidad;
                hoja.Cell(fila, 4).Value = resultado.TotalCasos > 0 ? (double)criterio.Cantidad / resultado.TotalCasos : 0;
                hoja.Cell(fila, 4).Style.NumberFormat.Format = "0.0%";
                fila++;
            }

        if (fila == 2)
            hoja.Cell(fila, 1).Value = "Sin datos para los filtros aplicados.";
        else
            hoja.Range(1, 1, fila - 1, 4).SetAutoFilter();

        hoja.SheetView.FreezeRows(1);
        hoja.Column(1).Width = 24;
        hoja.Column(2).Width = 70;
        hoja.Column(3).Width = 12;
        hoja.Column(4).Width = 14;
    }

    private static void EstiloEncabezado(IXLRange rango)
    {
        rango.Style.Font.SetBold().Font.SetFontColor(XLColor.White);
        rango.Style.Fill.SetBackgroundColor(XLColor.FromHtml(Verde));
    }

    private static void ArmarHojaMeses(XLWorkbook workbook, ReporteResultadoDto resultado)
    {
        var hoja = workbook.Worksheets.Add("Por mes");

        hoja.Cell(1, 1).Value = "Mes";
        hoja.Cell(1, 2).Value = "Casos ingresados";
        EstiloEncabezado(hoja.Range(1, 1, 1, 2));
        hoja.SheetView.FreezeRows(1);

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

    private static readonly Dictionary<string, string> ColoresVariante = new()
    {
        ["primary"] = "#1F5C55", ["secondary"] = "#8A8178", ["success"] = "#4F7A5A", ["danger"] = "#8F1D1D",
        ["warning"] = "#C0532B", ["info"] = "#2C7A8C", ["dark"] = "#17322F"
    };
    private static readonly string[] Paleta = { "#1F5C55", "#B4552E", "#2C7A8C", "#E9BE9C", "#874A3B", "#4F7A5A", "#8A8178", "#624037" };

    private static string ColorDe(ConteoDto c, int i) =>
        c.Color is not null && ColoresVariante.TryGetValue(c.Color, out var hex) ? hex : Paleta[i % Paleta.Length];

    private static string Porcentaje(int cantidad, int total) =>
        (total > 0 ? Math.Round((double)cantidad / total * 100, 1) : 0).ToString(Cultura) + "%";

    public byte[] GenerarPdf(ReporteResultadoDto resultado, List<FiltroAplicadoDto> filtrosAplicados)
    {
        var documento = Document.Create(contenedor =>
        {
            contenedor.Page(pagina => Portada(pagina, filtrosAplicados));

            contenedor.Page(pagina =>
            {
                pagina.Size(PageSizes.A4);
                pagina.Margin(1.5f, Unit.Centimetre);
                pagina.DefaultTextStyle(x => x.FontSize(10));

                pagina.Header().PaddingBottom(8).BorderBottom(1).BorderColor(Colors.Grey.Lighten2).Row(fila =>
                {
                    fila.RelativeItem().Text(t =>
                    {
                        t.Span("Res").Bold().FontSize(14).FontColor(Verde);
                        t.Span("Q").Bold().FontSize(14).FontColor(Terracota);
                    });
                    fila.RelativeItem().AlignRight().AlignMiddle().Text("Reporte de situaciones").FontSize(9).FontColor(Colors.Grey.Darken1);
                });

                pagina.Content().PaddingVertical(14).Column(col =>
                {
                    col.Spacing(18);

                    col.Item().Element(c => SeccionFiltros(c, filtrosAplicados));
                    col.Item().Element(c => SeccionTotales(c, resultado));
                    col.Item().ShowEntire().Element(c => GraficoDona(c, "Distribución por estado", resultado.PorEstado, resultado.TotalCasos));
                    col.Item().ShowEntire().Element(c => GraficoBarras(c, "Distribución por prioridad", resultado.PorPrioridad, resultado.TotalCasos));
                    col.Item().ShowEntire().Element(c => GraficoBarras(c, "Casos por responsable", resultado.PorResponsable, resultado.TotalCasos));
                    col.Item().ShowEntire().Element(c => GraficoMeses(c, resultado));
                    col.Item().Element(c => GraficoGrupos(c, resultado));
                });

                pagina.Footer().BorderTop(1).BorderColor(Colors.Grey.Lighten2).PaddingTop(5).Row(fila =>
                {
                    fila.RelativeItem().Text(NotaPrivacidad).FontSize(8).Italic().FontColor(Colors.Grey.Darken1);
                    fila.ConstantItem(90).AlignRight().Text(x =>
                    {
                        x.Span("Página ").FontSize(8);
                        x.CurrentPageNumber().FontSize(8);
                        x.Span(" de ").FontSize(8);
                        x.TotalPages().FontSize(8);
                    });
                });
            });
        });

        return documento.GeneratePdf();
    }

    private static void Portada(PageDescriptor pagina, List<FiltroAplicadoDto> filtros)
    {
        pagina.Size(PageSizes.A4);
        pagina.Margin(0);
        pagina.PageColor(Verde);
        pagina.Content().Padding(2.5f, Unit.Centimetre).Column(col =>
        {
            col.Item().Text(t =>
            {
                t.Span("Res").Bold().FontSize(28).FontColor(Colors.White);
                t.Span("Q").Bold().FontSize(28).FontColor("#E7A784");
            });
            col.Item().PaddingTop(2).Text("Municipio de San Miguel").FontSize(11).FontColor("#AFC0BC");

            col.Item().PaddingTop(190).Width(110).Background("#F6F3EE").Padding(14).Image(EmailService.Isotipo);
            col.Item().PaddingTop(26).Text("REPORTE").FontSize(11).Bold().FontColor("#E7A784").LetterSpacing(0.15f);
            col.Item().PaddingTop(6).Text("Reporte de situaciones").FontSize(38).Bold().FontColor(Colors.White);
            col.Item().PaddingTop(8).Text(Subtitulo).FontSize(12).FontColor("#AFC0BC");

            col.Item().PaddingTop(110).Text($"Generado el {DateTime.Now.ToString("dd/MM/yyyy HH:mm", Cultura)}").FontSize(11).FontColor(Colors.White);
            col.Item().PaddingTop(4).Text(filtros.Count == 0
                    ? "Sin filtros: abarca todos los casos registrados."
                    : "Filtros: " + string.Join(" · ", filtros.Select(f => $"{f.Campo} {f.Valor}")))
                .FontSize(10).FontColor("#AFC0BC");
            col.Item().PaddingTop(30).Text(NotaPrivacidad).FontSize(9).Italic().FontColor("#AFC0BC");
        });
    }

    private static void SeccionFiltros(IContainer contenedor, List<FiltroAplicadoDto> filtros)
    {
        contenedor.Background("#F6F3EE").Padding(10).Column(col =>
        {
            col.Item().Text("Filtros aplicados").Bold();

            if (filtros.Count == 0)
            {
                col.Item().PaddingTop(3).Text("Ninguno — el reporte abarca todos los casos registrados.").FontSize(9);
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
            fila.Spacing(6);
            foreach (var (etiqueta, valor) in TotalesParaMostrar(resultado))
            {
                fila.RelativeItem().BorderTop(3).BorderColor(Verde).Background("#F6F3EE")
                    .Padding(8).Column(col =>
                    {
                        col.Item().Text(valor.ToString()).FontSize(20).Bold().FontColor(Verde);
                        col.Item().Text(etiqueta).FontSize(8).FontColor(Colors.Grey.Darken1);
                    });
            }
        });
    }

    private static void Titulo(ColumnDescriptor col, string titulo) =>
        col.Item().PaddingBottom(8).Text(titulo).Bold().FontSize(12).FontColor(Verde);

    private static void SinDatos(ColumnDescriptor col) =>
        col.Item().Text("Sin datos para los filtros aplicados.").FontSize(9).FontColor(Colors.Grey.Darken1);

    /// <summary>Dona dibujada como SVG (sin dependencias nuevas) con su leyenda.</summary>
    private static void GraficoDona(IContainer contenedor, string titulo, List<ConteoDto> datos, int total)
    {
        contenedor.Column(col =>
        {
            Titulo(col, titulo);
            if (datos.Sum(d => d.Cantidad) == 0) { SinDatos(col); return; }

            const double radio = 52, circunferencia = 2 * Math.PI * radio;
            var inv = CultureInfo.InvariantCulture;
            var svg = new System.Text.StringBuilder("<svg xmlns='http://www.w3.org/2000/svg' width='140' height='140' viewBox='0 0 140 140'>");
            svg.Append($"<circle cx='70' cy='70' r='{radio}' fill='none' stroke='#EFEAE2' stroke-width='22'/>");
            double acumulado = 0;
            for (var i = 0; i < datos.Count; i++)
            {
                if (datos[i].Cantidad == 0) continue;
                var largo = circunferencia * datos[i].Cantidad / total;
                svg.Append(string.Create(inv, $"<circle cx='70' cy='70' r='{radio}' fill='none' stroke='{ColorDe(datos[i], i)}' stroke-width='22' stroke-dasharray='{largo} {circunferencia - largo}' stroke-dashoffset='{-acumulado}' transform='rotate(-90 70 70)'/>"));
                acumulado += largo;
            }
            svg.Append("</svg>");

            col.Item().Row(fila =>
            {
                fila.ConstantItem(140).Height(140).Svg(svg.ToString());
                fila.RelativeItem().PaddingLeft(20).AlignMiddle().Column(leyenda =>
                {
                    leyenda.Spacing(6);
                    for (var i = 0; i < datos.Count; i++)
                    {
                        var d = datos[i];
                        leyenda.Item().Row(r =>
                        {
                            r.ConstantItem(10).Height(10).AlignMiddle().Background(ColorDe(d, i));
                            r.RelativeItem().PaddingLeft(8).Text(d.Nombre).FontSize(10);
                            r.AutoItem().Text($"{d.Cantidad} · {Porcentaje(d.Cantidad, total)}").FontSize(10).SemiBold();
                        });
                    }
                });
            });
        });
    }

    private static void GraficoBarras(IContainer contenedor, string titulo, List<ConteoDto> datos, int total)
    {
        contenedor.Column(col =>
        {
            Titulo(col, titulo);
            if (datos.Count == 0) { SinDatos(col); return; }

            var maximo = Math.Max(1, datos.Max(d => d.Cantidad));
            for (var i = 0; i < datos.Count; i++)
            {
                var d = datos[i];
                var largo = (float)d.Cantidad / maximo;
                col.Item().PaddingBottom(5).Row(fila =>
                {
                    fila.ConstantItem(120).AlignMiddle().Text(d.Nombre).FontSize(9);
                    fila.RelativeItem().AlignMiddle().Row(barra =>
                    {
                        if (d.Cantidad > 0) barra.RelativeItem(largo).Height(12).Background(ColorDe(d, i));
                        if (largo < 1) barra.RelativeItem(1 - largo);
                    });
                    fila.ConstantItem(80).AlignRight().AlignMiddle().Text($"{d.Cantidad} · {Porcentaje(d.Cantidad, total)}").FontSize(9);
                });
            }
        });
    }

    private static void GraficoGrupos(IContainer contenedor, ReporteResultadoDto resultado)
    {
        contenedor.Column(col =>
        {
            col.Spacing(10);
            Titulo(col, "Casos por grupo de evaluación y criterio");
            if (resultado.PorGrupo.Count == 0) { SinDatos(col); return; }

            foreach (var grupo in resultado.PorGrupo)
            {
                col.Item().ShowEntire().Column(g =>
                {
                    g.Item().PaddingBottom(4).Text($"{grupo.Nombre} · {grupo.Casos} caso(s)").Bold().FontSize(10).FontColor(Verde);
                    var maximo = Math.Max(1, grupo.Criterios.Max(c => c.Cantidad));
                    foreach (var c in grupo.Criterios)
                    {
                        var largo = (float)c.Cantidad / maximo;
                        g.Item().PaddingBottom(4).Row(fila =>
                        {
                            fila.RelativeItem(5).AlignMiddle().Text(c.Nombre).FontSize(8);
                            fila.RelativeItem(4).AlignMiddle().Row(barra =>
                            {
                                if (c.Cantidad > 0) barra.RelativeItem(largo).Height(10).Background(Verde);
                                if (largo < 1) barra.RelativeItem(1 - largo);
                            });
                            fila.ConstantItem(40).AlignRight().AlignMiddle().Text(c.Cantidad.ToString()).FontSize(9);
                        });
                    }
                });
            }
        });
    }

    private static void GraficoMeses(IContainer contenedor, ReporteResultadoDto resultado)
    {
        contenedor.Column(col =>
        {
            Titulo(col, "Ingresos por mes (últimos 6 meses)");
            if (resultado.PorMes.Count == 0) { SinDatos(col); return; }

            var maximo = Math.Max(1, resultado.PorMes.Max(m => m.Cantidad));
            col.Item().Row(fila =>
            {
                foreach (var mes in resultado.PorMes)
                {
                    var alto = Math.Max(0.5f, 80f * mes.Cantidad / maximo);
                    fila.RelativeItem().Column(c =>
                    {
                        c.Item().Height(100 - alto).AlignBottom().AlignCenter().Text(mes.Cantidad.ToString()).FontSize(9).SemiBold();
                        c.Item().PaddingHorizontal(14).Height(alto).Background(Verde);
                        c.Item().PaddingTop(4).AlignCenter().Text(new DateTime(mes.Anio, mes.Mes, 1).ToString("MMM yy", Cultura)).FontSize(8);
                    });
                }
            });
        });
    }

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
