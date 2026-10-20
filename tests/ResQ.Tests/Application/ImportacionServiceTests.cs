using ClosedXML.Excel;
using ResQ.Application.DTOs;
using ResQ.Application.Services;

namespace ResQ.Tests.Application;

/// <summary>Lectura de la hoja de respuestas del Google Form de la DDA.</summary>
public class ImportacionServiceTests
{
    private readonly ImportacionService _sut = new();

    private static readonly string[] Encabezados =
    {
        "Marca temporal", "Correo", "Apellido y Nombre del niño/a o adolescente*", "DNI", "Fecha de Nacimiento*", "Edad",
        "Domicilio", "Jardín / Escuela a la que asiste (en caso de que corresponda)", "CRITERIOS",
        "GRUPO Nº1: SALUD", "GRUPO Nº2: EDUCACIÓN", "GRUPO Nº3: VIOLENCIAS", "GRUPO Nº4: VULNERABILIDAD SOCIAL",
        "GRUPO Nº5: DISCAPACIDAD",
        "COMENTARIOS (Aquí volcar los datos que se crean relevantes conocer y ampliar. Ej: situación habitacional, grupo familiar, contexto social).",
        "¿Requiere mesa de articulación?", "Área que solicita el ingreso a la DDA*",
        "Apellido y nombre del/la solicitante (persona que completa el formulario)*\n",
        "Teléfono de contacto del/la solicitante (persona que completa el formulario)", "¿Es derivado desde HSU? "
    };

    private static DatosMaestrosDto Maestros(int? genericaId = 99) => new()
    {
        Entidades = new()
        {
            new OpcionDto { Id = 5, Nombre = "Escuela Primaria N° 5" },
            new OpcionDto { Id = 6, Nombre = "Escuela Secundaria N° 12" },
            new OpcionDto { Id = 7, Nombre = "Hospital Municipal" }
        },
        EntidadGenericaId = genericaId,
        Criterios = new()
        {
            new CriterioConGrupoDto { Id = 1, Grupo = "Salud", Descripcion = "SIN PROBLEMAS DE SALUD." },
            new CriterioConGrupoDto { Id = 2, Grupo = "Educación", Descripcion = "Niña/o en edad escolar con alto grado de analfabetismo." },
            new CriterioConGrupoDto { Id = 3, Grupo = "Educación", Descripcion = "Riesgo de deserción escolar." },
            new CriterioConGrupoDto { Id = 4, Grupo = "Educación", Descripcion = "Riesgo de deserción escolar y laboral." },
            new CriterioConGrupoDto { Id = 5, Grupo = "Violencias", Descripcion = "Ambiente hostil/violento en el hogar." },
            new CriterioConGrupoDto { Id = 6, Grupo = "Vulnerabilidad", Descripcion = "Vivienda precaria, sin servicios básicos." },
            new CriterioConGrupoDto { Id = 7, Grupo = "Discapacidad", Descripcion = "SIN PROBLEMAS DE DISCAPACIDAD." }
        }
    };

    /// <summary>La fila del ejemplo real que mando el usuario.</summary>
    private static object?[] FilaEjemplo() => new object?[]
    {
        new DateTime(2026, 10, 5, 19, 43, 28), "lourdes.nu98@gmail.com", "Mario Gutierrez", 80569754.0,
        new DateTime(2020, 7, 20), 6.0, "Dr Angel Gallardo 842", "Cooperativa Escuela Media N4", null,
        "SIN PROBLEMAS DE SALUD.",
        "Niña/o en edad escolar con alto grado de analfabetismo., Riesgo de deserción escolar.",
        "Ambiente hostil/violento en el hogar.", "Vivienda precaria, sin servicios básicos.",
        "SIN PROBLEMAS DE DISCAPACIDAD.",
        "Mario ha llegado varias veces al colegio con lesiones.", "Sí", "Escuela Primaria", "Alberto Martinez",
        1130221838.0, "No"
    };

    private static MemoryStream Excel(params object?[][] filas)
    {
        using var workbook = new XLWorkbook();
        var hoja = workbook.Worksheets.Add("Respuestas de formulario 1");
        for (var c = 0; c < Encabezados.Length; c++) hoja.Cell(1, c + 1).Value = Encabezados[c];

        for (var f = 0; f < filas.Length; f++)
            for (var c = 0; c < filas[f].Length; c++)
            {
                var valor = filas[f][c];
                if (valor is null) continue;
                hoja.Cell(f + 2, c + 1).Value = valor switch
                {
                    DateTime d => d,
                    double n => n,
                    _ => valor.ToString()!
                };
            }

        var stream = new MemoryStream();
        workbook.SaveAs(stream);
        stream.Position = 0;
        return stream;
    }

    private static object?[] Con(int columna, object? valor)
    {
        var fila = FilaEjemplo();
        fila[columna] = valor;
        return fila;
    }

    private const int ColDni = 3, ColDomicilio = 6, ColGrupo2 = 10, ColArea = 16;

    [Fact]
    public void Lee_el_caso_del_ejemplo_del_google_form()
    {
        var resultado = _sut.Leer(Excel(FilaEjemplo()), Maestros());

        Assert.True(resultado.Exito);
        var caso = Assert.Single(resultado.Filas);
        Assert.Equal(2, caso.Fila);
        Assert.Equal("Mario Gutierrez", caso.NombreMenor);
        Assert.Equal("80569754", caso.DNI);
        Assert.Equal(new DateTime(2020, 7, 20), caso.FechaNacimiento);
        Assert.Equal("Dr Angel Gallardo", caso.Calle);
        Assert.Equal("842", caso.Altura);
        Assert.Equal("lourdes.nu98@gmail.com", caso.MailSolicitante);
        Assert.Equal("Alberto Martinez", caso.NombreSolicitante);
        Assert.Equal("1130221838", caso.TelefonoSolicitante);
        Assert.Equal(new DateTime(2026, 10, 5, 19, 43, 28), caso.FechaCarga);
        Assert.Equal("A definir", caso.MesaArticulacion);
        Assert.Empty(caso.Errores);
    }

    [Fact]
    public void El_area_que_solicita_se_asigna_a_la_entidad_aunque_falte_el_numero()
    {
        var caso = _sut.Leer(Excel(FilaEjemplo()), Maestros()).Filas.Single();

        Assert.Equal(5, caso.EntidadId);   // "Escuela Primaria" -> "Escuela Primaria N° 5"
        Assert.DoesNotContain(caso.Advertencias, a => a.Contains("entidad"));
    }

    [Fact]
    public void El_jardin_o_escuela_se_antepone_a_los_comentarios_y_hsu_se_ignora()
    {
        var caso = _sut.Leer(Excel(FilaEjemplo()), Maestros()).Filas.Single();

        Assert.StartsWith("Jardín / Escuela: Cooperativa Escuela Media N4", caso.Comentarios);
        Assert.Contains("Mario ha llegado varias veces al colegio", caso.Comentarios);
        Assert.DoesNotContain("HSU", caso.Comentarios);
    }

    [Fact]
    public void Reconoce_los_criterios_sin_partir_por_comas_y_prefiere_el_mas_largo()
    {
        var resultado = _sut.Leer(Excel(FilaEjemplo(),
            Con(ColGrupo2, "Riesgo de deserción escolar y laboral.")), Maestros());

        // Fila 1: la coma interna de "Vivienda precaria, sin servicios básicos." no lo parte.
        Assert.Equal(new[] { 1, 2, 3, 5, 6, 7 }, resultado.Filas[0].CriteriosSeleccionados.Order());
        Assert.Empty(resultado.Filas[0].Advertencias);

        // Fila 2: el criterio largo no se confunde con el corto que contiene.
        Assert.Contains(4, resultado.Filas[1].CriteriosSeleccionados);
        Assert.DoesNotContain(3, resultado.Filas[1].CriteriosSeleccionados);
    }

    [Fact]
    public void Un_criterio_que_no_existe_da_advertencia_pero_no_error()
    {
        var caso = _sut.Leer(Excel(Con(ColGrupo2, "Algo inventado por alguien")), Maestros()).Filas.Single();

        Assert.True(caso.Valida);
        Assert.Contains(caso.Advertencias, a => a.Contains("algo inventado por alguien"));
    }

    [Fact]
    public void Lee_varios_casos_uno_abajo_del_otro_y_saltea_las_filas_en_blanco()
    {
        var resultado = _sut.Leer(Excel(FilaEjemplo(), new object?[0], Con(ColDni, 12345678.0)), Maestros());

        Assert.Equal(new[] { 2, 4 }, resultado.Filas.Select(f => f.Fila));
        Assert.Equal("12345678", resultado.Filas[1].DNI);
    }

    [Theory]
    [InlineData("Av. Sin Numero")]
    [InlineData("")]
    public void Un_domicilio_sin_numero_es_un_error_de_esa_fila(string domicilio)
    {
        var caso = _sut.Leer(Excel(Con(ColDomicilio, domicilio)), Maestros()).Filas.Single();

        Assert.False(caso.Valida);
        Assert.Contains(caso.Errores, e => e.Contains("omicilio"));
    }

    [Theory]
    [InlineData("Calle 25 de Mayo 1234", "Calle 25 de Mayo", "1234")]
    [InlineData("Piovano, 111", "Piovano", "111")]
    [InlineData("Ruta 8 S/N", "Ruta 8", "S/N")]
    public void Separa_calle_y_altura_tomando_el_ultimo_numero(string domicilio, string calle, string altura)
    {
        var caso = _sut.Leer(Excel(Con(ColDomicilio, domicilio)), Maestros()).Filas.Single();

        Assert.Equal(calle, caso.Calle);
        Assert.Equal(altura, caso.Altura);
    }

    [Fact]
    public void Un_area_desconocida_usa_la_entidad_generica_y_avisa()
    {
        var caso = _sut.Leer(Excel(Con(ColArea, "Club de barrio")), Maestros()).Filas.Single();

        Assert.Equal(99, caso.EntidadId);
        Assert.True(caso.Valida);
        Assert.Contains(caso.Advertencias, a => a.Contains("Club de barrio"));
    }

    [Fact]
    public void Un_area_que_coincide_con_varias_entidades_no_adivina()
    {
        var caso = _sut.Leer(Excel(Con(ColArea, "Escuela")), Maestros()).Filas.Single();

        Assert.Equal(99, caso.EntidadId);
        Assert.Contains(caso.Advertencias, a => a.Contains("varias"));
    }

    [Fact]
    public void Sin_entidad_generica_un_area_desconocida_es_un_error()
    {
        var caso = _sut.Leer(Excel(Con(ColArea, "Club de barrio")), Maestros(genericaId: null)).Filas.Single();

        Assert.False(caso.Valida);
    }

    [Fact]
    public void Un_dni_repetido_dentro_del_archivo_se_marca_como_duplicado()
    {
        var resultado = _sut.Leer(Excel(FilaEjemplo(), FilaEjemplo()), Maestros());

        Assert.False(resultado.Filas[0].DniDuplicado);
        Assert.True(resultado.Filas[1].DniDuplicado);
    }

    [Fact]
    public void Un_archivo_que_no_es_excel_da_error()
    {
        var resultado = _sut.Leer(new MemoryStream(new byte[] { 1, 2, 3 }), Maestros());

        Assert.False(resultado.Exito);
        Assert.NotEmpty(resultado.Errores);
    }

    [Fact]
    public void Una_hoja_sin_las_columnas_del_form_da_error_indicando_cuales()
    {
        using var workbook = new XLWorkbook();
        workbook.Worksheets.Add("Hoja").Cell(1, 1).Value = "Otra cosa";
        var stream = new MemoryStream();
        workbook.SaveAs(stream);
        stream.Position = 0;

        var resultado = _sut.Leer(stream, Maestros());

        Assert.False(resultado.Exito);
        Assert.Contains("DNI", resultado.Errores.Single());
    }

    [Fact]
    public void Una_hoja_con_encabezados_pero_sin_casos_da_error()
    {
        var resultado = _sut.Leer(Excel(), Maestros());

        Assert.False(resultado.Exito);
    }
}
