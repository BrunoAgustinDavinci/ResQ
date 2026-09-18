using ClosedXML.Excel;
using ResQ.Application.DTOs;
using ResQ.Application.Services;

namespace ResQ.Tests.Application;

public class ImportacionServiceTests
{
    private readonly ImportacionService _sut = new();

    private static DatosMaestrosDto Maestros() => new()
    {
        Entidades = new()
        {
            new OpcionDto { Id = 5, Nombre = "Escuela Primaria N° 5" },
            new OpcionDto { Id = 9, Nombre = "Hospital Central" }
        },
        Prioridades = new()
        {
            new OpcionDto { Id = 1, Nombre = "Crítico" },
            new OpcionDto { Id = 3, Nombre = "Medio" }
        },
        Criterios = new()
        {
            new CriterioConGrupoDto { Id = 11, Grupo = "Vulnerabilidad Familiar", Descripcion = "Ausentismo escolar reiterado" },
            new CriterioConGrupoDto { Id = 22, Grupo = "Salud", Descripcion = "Ausencia de controles médicos" }
        }
    };

    /// <summary>
    /// Completa la plantilla real generada por el servicio, como haria una
    /// persona: escribe en la columna Valor y marca criterios con una X.
    /// </summary>
    private MemoryStream CompletarPlantilla(
        Dictionary<string, string> valores, params string[] criteriosAMarcar)
    {
        var plantilla = _sut.GenerarPlantilla(Maestros());

        using var original = new MemoryStream(plantilla);
        using var workbook = new XLWorkbook(original);

        var hoja = workbook.Worksheet("Formulario");
        foreach (var fila in hoja.RangeUsed()!.Rows())
        {
            var etiqueta = fila.Cell(1).GetFormattedString().Trim();
            if (valores.TryGetValue(etiqueta, out var valor))
                fila.Cell(2).Value = valor;
        }

        var hojaCriterios = workbook.Worksheet("Criterios");
        foreach (var fila in hojaCriterios.RangeUsed()!.Rows())
        {
            var descripcion = fila.Cell(2).GetFormattedString().Trim();
            if (criteriosAMarcar.Contains(descripcion))
                fila.Cell(3).Value = "X";
        }

        var completado = new MemoryStream();
        workbook.SaveAs(completado);
        completado.Position = 0;
        return completado;
    }

    [Fact]
    public void GenerarPlantilla_produce_un_xlsx_con_las_tres_hojas()
    {
        var bytes = _sut.GenerarPlantilla(Maestros());

        using var stream = new MemoryStream(bytes);
        using var workbook = new XLWorkbook(stream);

        Assert.Equal(
            new[] { "Formulario", "Criterios", "Valores válidos" },
            workbook.Worksheets.Select(w => w.Name));
    }

    [Fact]
    public void GenerarPlantilla_lista_los_valores_validos_de_los_desplegables()
    {
        // Sin esto, quien completa la plantilla afuera no tiene como saber que
        // escribir en Institucion o Prioridad.
        var bytes = _sut.GenerarPlantilla(Maestros());

        using var stream = new MemoryStream(bytes);
        using var workbook = new XLWorkbook(stream);
        var ayuda = string.Join(" ", workbook.Worksheet("Valores válidos").RangeUsed()!.Cells()
            .Select(c => c.GetFormattedString()));

        Assert.Contains("Escuela Primaria N° 5", ayuda);
        Assert.Contains("Crítico", ayuda);
    }

    [Fact]
    public void GenerarPlantilla_ofrece_desplegables_en_los_campos_de_valores_cerrados()
    {
        // FUN-02: quien completa elige de una lista en vez de escribir a mano.
        var bytes = _sut.GenerarPlantilla(Maestros());

        using var stream = new MemoryStream(bytes);
        using var workbook = new XLWorkbook(stream);

        var hoja = workbook.Worksheet("Formulario");
        string? ListaDe(string etiqueta)
        {
            var fila = hoja.RangeUsed()!.Rows().First(r => r.Cell(1).GetFormattedString() == etiqueta);
            var celda = hoja.Cell(fila.RowNumber(), 2);
            return hoja.DataValidations.FirstOrDefault(v => v.Ranges.Any(r => r.Contains(celda)))?.Value;
        }

        Assert.Contains("Valores válidos", ListaDe("Institución (entidad)"));
        Assert.Contains("Valores válidos", ListaDe("Prioridad"));
        Assert.Equal("\"Sí,No\"", ListaDe("¿Requiere mesa de articulación? (Sí/No)"));

        var criterios = workbook.Worksheet("Criterios");
        Assert.Contains(criterios.DataValidations,
            v => v.Value == "\"Sí,No\"" && v.Ranges.Any(r => r.Contains(criterios.Cell(4, 3))));
    }

    [Fact]
    public void Leer_toma_como_marcado_el_Si_del_desplegable_y_la_X_de_plantillas_viejas()
    {
        // CompletarPlantilla marca con X (plantillas viejas); se reemplaza por el
        // "Sí" que ofrece el desplegable y ambos tienen que contar.
        using var completada = CompletarPlantilla(new() { ["Nombre del menor"] = "Test" },
            "Ausentismo escolar reiterado", "Ausencia de controles médicos");

        using var workbook = new XLWorkbook(completada);
        foreach (var fila in workbook.Worksheet("Criterios").RangeUsed()!.Rows())
            if (fila.Cell(2).GetFormattedString() == "Ausentismo escolar reiterado")
                fila.Cell(3).Value = "Sí";

        using var archivo = new MemoryStream();
        workbook.SaveAs(archivo);
        archivo.Position = 0;

        var seleccionados = _sut.Leer(archivo, Maestros()).Datos.CriteriosSeleccionados;
        Assert.Equal(new[] { 11, 22 }, seleccionados.OrderBy(x => x));
    }

    [Fact]
    public void GenerarPlantilla_incluye_todos_los_criterios_agrupados()
    {
        var bytes = _sut.GenerarPlantilla(Maestros());

        using var stream = new MemoryStream(bytes);
        using var workbook = new XLWorkbook(stream);
        var criterios = string.Join(" ", workbook.Worksheet("Criterios").RangeUsed()!.Cells()
            .Select(c => c.GetFormattedString()));

        Assert.Contains("Vulnerabilidad Familiar", criterios);
        Assert.Contains("Ausentismo escolar reiterado", criterios);
        Assert.Contains("Ausencia de controles médicos", criterios);
    }

    [Fact]
    public void Leer_una_plantilla_completada_devuelve_todos_los_campos()
    {
        // Round-trip completo: se genera la plantilla, se completa, y se lee.
        // Si la plantilla y el lector se desincronizan, este test falla.
        using var archivo = CompletarPlantilla(new()
        {
            ["Nombre del menor"] = "Sofía Gómez",
            ["DNI"] = "45123678",
            ["Fecha de nacimiento"] = "22/07/2015",
            ["Edad"] = "10",
            ["Calle"] = "Rivadavia",
            ["Altura"] = "345",
            ["Código postal"] = "1704",
            ["Nombre del solicitante"] = "Carlos Gómez",
            ["Email del solicitante"] = "cgomez@gmail.com",
            ["Teléfono del solicitante"] = "011-6734-2210",
            ["Institución (entidad)"] = "Escuela Primaria N° 5",
            ["Prioridad"] = "Crítico",
            ["Comentarios"] = "Detectado por la docente."
        }, "Ausentismo escolar reiterado");

        var resultado = _sut.Leer(archivo, Maestros());

        Assert.True(resultado.Exito);
        Assert.Empty(resultado.Errores);

        var d = resultado.Datos;
        Assert.Equal("Sofía Gómez", d.NombreMenor);
        Assert.Equal("45123678", d.DNI);
        Assert.Equal("2015-07-22", d.FechaNacimiento);   // normalizado para un input date
        Assert.Equal(10, d.Edad);
        Assert.Equal("1704", d.CodigoPostal);
        Assert.Equal(5, d.EntidadId);                     // nombre traducido a id
        Assert.Equal(1, d.PrioridadId);
        Assert.Equal(new[] { 11 }, d.CriteriosSeleccionados);
    }

    [Fact]
    public void Leer_tolera_diferencias_de_mayusculas_acentos_y_espacios()
    {
        // Quien completa la plantilla escribe a mano: no tiene por que clavar
        // el texto exacto de la lista.
        using var archivo = CompletarPlantilla(new()
        {
            ["Nombre del menor"] = "Test",
            ["Prioridad"] = "  critico  ",
            ["Institución (entidad)"] = "hospital central"
        });

        var resultado = _sut.Leer(archivo, Maestros());

        Assert.Equal(1, resultado.Datos.PrioridadId);
        Assert.Equal(9, resultado.Datos.EntidadId);
        Assert.Empty(resultado.Advertencias);
    }

    [Fact]
    public void Leer_avisa_cuando_un_valor_no_esta_en_la_lista_pero_no_falla()
    {
        using var archivo = CompletarPlantilla(new()
        {
            ["Nombre del menor"] = "Test",
            ["Institución (entidad)"] = "Escuela que no existe"
        });

        var resultado = _sut.Leer(archivo, Maestros());

        Assert.True(resultado.Exito);   // el resto de los datos sirve igual
        Assert.Null(resultado.Datos.EntidadId);
        Assert.Contains(resultado.Advertencias, a => a.Contains("Escuela que no existe"));
    }

    [Fact]
    public void Leer_avisa_cuando_la_fecha_no_se_entiende()
    {
        using var archivo = CompletarPlantilla(new()
        {
            ["Nombre del menor"] = "Test",
            ["Fecha de nacimiento"] = "el año pasado"
        });

        var resultado = _sut.Leer(archivo, Maestros());

        Assert.Null(resultado.Datos.FechaNacimiento);
        Assert.Contains(resultado.Advertencias, a => a.Contains("fecha de nacimiento"));
    }

    [Theory]
    [InlineData("Sí", true)]
    [InlineData("si", true)]
    [InlineData("SI", true)]
    [InlineData("X", true)]
    [InlineData("No", false)]
    [InlineData("", false)]
    public void Leer_interpreta_la_mesa_de_articulacion_en_varias_formas(string escrito, bool esperado)
    {
        using var archivo = CompletarPlantilla(new()
        {
            ["Nombre del menor"] = "Test",
            ["¿Requiere mesa de articulación? (Sí/No)"] = escrito
        });

        var resultado = _sut.Leer(archivo, Maestros());

        Assert.Equal(esperado, resultado.Datos.RequiereMesaArticulacion);
    }

    [Fact]
    public void Leer_un_archivo_que_no_es_excel_devuelve_un_error_legible()
    {
        using var basura = new MemoryStream(System.Text.Encoding.UTF8.GetBytes("esto no es un xlsx"));

        var resultado = _sut.Leer(basura, Maestros());

        Assert.False(resultado.Exito);
        Assert.Contains(resultado.Errores, e => e.Contains("no es un Excel válido"));
    }

    [Fact]
    public void Leer_un_excel_sin_la_hoja_Formulario_explica_que_falta()
    {
        using var otro = new XLWorkbook();
        otro.Worksheets.Add("Otra cosa").Cell(1, 1).Value = "x";
        using var stream = new MemoryStream();
        otro.SaveAs(stream);
        stream.Position = 0;

        var resultado = _sut.Leer(stream, Maestros());

        Assert.False(resultado.Exito);
        Assert.Contains(resultado.Errores, e => e.Contains("Formulario"));
    }

    [Fact]
    public void Leer_una_plantilla_vacia_avisa_en_vez_de_devolver_datos_en_blanco()
    {
        using var archivo = CompletarPlantilla(new());

        var resultado = _sut.Leer(archivo, Maestros());

        Assert.False(resultado.Exito);
        Assert.Contains(resultado.Errores, e => e.Contains("vacía"));
    }

    [Fact]
    public void Leer_reconoce_el_criterio_aunque_le_hayan_editado_la_descripcion()
    {
        // El id viaja en una columna oculta justamente para este caso.
        var plantilla = _sut.GenerarPlantilla(Maestros());
        using var original = new MemoryStream(plantilla);
        using var workbook = new XLWorkbook(original);

        workbook.Worksheet("Formulario").Cell(5, 2).Value = "Test";

        var hojaCriterios = workbook.Worksheet("Criterios");
        foreach (var fila in hojaCriterios.RangeUsed()!.Rows())
        {
            if (fila.Cell(4).GetFormattedString().Trim() == "22")
            {
                fila.Cell(2).Value = "texto cambiado a mano por alguien";
                fila.Cell(3).Value = "X";
            }
        }

        using var completado = new MemoryStream();
        workbook.SaveAs(completado);
        completado.Position = 0;

        var resultado = _sut.Leer(completado, Maestros());

        Assert.Equal(new[] { 22 }, resultado.Datos.CriteriosSeleccionados);
    }
}
