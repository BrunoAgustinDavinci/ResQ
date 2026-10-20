using ClosedXML.Excel;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using ResQ.Application.DTOs;
using ResQ.Application.Services;
using ResQ.Domain.Entities;
using ResQ.Infrastructure.Data;
using ResQ.Web.Controllers;
using ResQ.Web.Models;

namespace ResQ.Tests.Web;

/// <summary>Importacion desde el Google Form: validacion de filas y creacion de casos.</summary>
public class ImportacionControllerTests
{
    private const string Clave = "clave-de-prueba-para-los-tests-32b";

    private static FilaImportadaDto FilaValida() => new()
    {
        Fila = 2, NombreMenor = "Mario Gutierrez", DNI = "80569754", FechaNacimiento = DateTime.Today.AddYears(-6),
        Calle = "Dr Angel Gallardo", Altura = "842", NombreSolicitante = "Alberto Martinez",
        MailSolicitante = "a@b.com", TelefonoSolicitante = "1130221838"
    };

    [Fact]
    public void Una_fila_completa_no_tiene_errores()
    {
        var fila = FilaValida();
        ValidacionImportacion.Validar(fila);
        Assert.Empty(fila.Errores);
    }

    [Theory]
    [InlineData("123")]
    [InlineData("abc")]
    [InlineData("")]
    public void Un_dni_invalido_es_error(string dni)
    {
        var fila = FilaValida();
        fila.DNI = dni;
        ValidacionImportacion.Validar(fila);
        Assert.NotEmpty(fila.Errores);
    }

    [Fact]
    public void Un_mayor_de_edad_o_una_fecha_futura_es_error()
    {
        var mayor = FilaValida();
        mayor.FechaNacimiento = DateTime.Today.AddYears(-30);
        ValidacionImportacion.Validar(mayor);
        Assert.NotEmpty(mayor.Errores);

        var futura = FilaValida();
        futura.FechaNacimiento = DateTime.Today.AddDays(5);
        ValidacionImportacion.Validar(futura);
        Assert.NotEmpty(futura.Errores);
    }

    [Fact]
    public void Un_correo_o_telefono_invalidos_son_error()
    {
        var fila = FilaValida();
        fila.MailSolicitante = "no-es-un-mail";
        fila.TelefonoSolicitante = "abc";
        ValidacionImportacion.Validar(fila);
        Assert.Equal(2, fila.Errores.Count);
    }

    // ------------------------------------------------------------ confirmacion
    private static byte[] ExcelConDosCasos()
    {
        using var workbook = new XLWorkbook();
        var hoja = workbook.Worksheets.Add("Respuestas de formulario 1");
        var encabezados = new[]
        {
            "Marca temporal", "Correo", "Apellido y Nombre del niño/a", "DNI", "Fecha de Nacimiento*", "Domicilio",
            "GRUPO Nº1: SALUD", "¿Requiere mesa de articulación?", "Área que solicita el ingreso a la DDA*",
            "Apellido y nombre del/la solicitante*", "Teléfono de contacto"
        };
        for (var c = 0; c < encabezados.Length; c++) hoja.Cell(1, c + 1).Value = encabezados[c];

        void Fila(int r, string dni, string domicilio)
        {
            hoja.Cell(r, 1).Value = new DateTime(2026, 10, 5, 19, 43, 0);
            hoja.Cell(r, 2).Value = "a@b.com";
            hoja.Cell(r, 3).Value = "Mario Gutierrez";
            hoja.Cell(r, 4).Value = dni;
            hoja.Cell(r, 5).Value = DateTime.Today.AddYears(-6);
            hoja.Cell(r, 6).Value = domicilio;
            hoja.Cell(r, 7).Value = "SIN PROBLEMAS DE SALUD.";
            hoja.Cell(r, 8).Value = "No";
            hoja.Cell(r, 9).Value = "Escuela Primaria";
            hoja.Cell(r, 10).Value = "Alberto Martinez";
            hoja.Cell(r, 11).Value = "1130221838";
        }
        Fila(2, "80569754", "Dr Angel Gallardo 842");
        Fila(3, "80569755", "Sin numero");   // fila invalida

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private static async Task<(FormularioController Controller, ResQDbContext Context, int PrioridadId, int ResponsableId)> Armar()
    {
        var context = TestDbContextFactory.Create();
        var estado = new Estado { Nombre = "Sin asignar", EsInicial = true };
        var prioridad = new Prioridad { Nombre = "Media", Descripcion = "m", Orden = 2 };
        var usuario = new Usuario { Nombre = "Ana", Apellido = "L", Mail = "a@resq.org", Contraseña = "x", IdRol = 1 };
        var escuela = new Entidad { Nombre = "Escuela Primaria N° 5" };
        var generica = new Entidad { Nombre = "Entidad Genérica", EsGenerica = true };
        var grupo = new Grupo { Nombre = "Salud" };
        context.AddRange(estado, prioridad, usuario, escuela, generica, grupo);
        await context.SaveChangesAsync();
        context.Criterio.Add(new Criterio { IdGrupo = grupo.Id, Descripcion = "SIN PROBLEMAS DE SALUD." });
        await context.SaveChangesAsync();

        var enc = new EncryptionService(Clave);
        var controller = new FormularioController(
            NullLogger<FormularioController>.Instance,
            new FormularioService(context, enc, new FakeGeocodificacionService()),
            new ImportacionService(),
            new CatalogoService(context))
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };
        return (controller, context, prioridad.Id, usuario.Id);
    }

    private static IFormFile Archivo(byte[] contenido) =>
        new FormFile(new MemoryStream(contenido), 0, contenido.Length, "archivo", "respuestas.xlsx");

    private static T Propiedad<T>(object json, string nombre) =>
        (T)json.GetType().GetProperty(nombre)!.GetValue(json)!;

    [Fact]
    public async Task Confirmar_crea_solo_las_filas_validas_elegidas_con_los_valores_del_lote()
    {
        var (controller, context, prioridadId, responsableId) = await Armar();

        var resultado = await controller.ImportarConfirmar(
            Archivo(ExcelConDosCasos()), prioridadId, responsableId, new[] { 2, 3 });

        var json = Assert.IsType<JsonResult>(resultado).Value!;
        Assert.Equal(1, Propiedad<int>(json, "creados"));
        Assert.Single(Propiedad<List<string>>(json, "omitidos"));   // la fila 3 (sin numero)

        var caso = context.Formulario.Single();
        Assert.Equal(prioridadId, caso.IdPrioridad);
        Assert.Equal(responsableId, caso.IdUsuarioResponsable);
        Assert.Equal(context.Estado.Single().Id, caso.IdEstado);
        Assert.Equal(context.Entidad.Single(e => !e.EsGenerica).Id, caso.EntidadId);
        Assert.Equal(new DateTime(2026, 10, 5, 19, 43, 0), caso.FechaCarga);
        Assert.Single(context.FormularioCriterio);
    }

    [Fact]
    public async Task Confirmar_sin_filas_o_sin_prioridad_valida_no_crea_nada()
    {
        var (controller, context, prioridadId, responsableId) = await Armar();

        await controller.ImportarConfirmar(Archivo(ExcelConDosCasos()), prioridadId, responsableId, Array.Empty<int>());
        await controller.ImportarConfirmar(Archivo(ExcelConDosCasos()), 999, responsableId, new[] { 2 });

        Assert.Empty(context.Formulario);
    }

    [Fact]
    public async Task Preview_marca_el_dni_que_ya_existe_en_la_base()
    {
        var (controller, _, prioridadId, responsableId) = await Armar();
        await controller.ImportarConfirmar(Archivo(ExcelConDosCasos()), prioridadId, responsableId, new[] { 2 });

        var resultado = await controller.ImportarPreview(Archivo(ExcelConDosCasos()));

        var json = Assert.IsType<JsonResult>(resultado).Value!;
        var filas = Propiedad<System.Collections.IEnumerable>(json, "filas").Cast<object>().ToList();
        Assert.True(Propiedad<bool>(filas[0], "dniDuplicado"));
        Assert.False(Propiedad<bool>(filas[1], "dniDuplicado"));
    }

    [Fact]
    public async Task Un_archivo_que_no_es_xlsx_se_rechaza()
    {
        var (controller, _, _, _) = await Armar();
        var archivo = new FormFile(new MemoryStream(new byte[] { 1 }), 0, 1, "archivo", "datos.csv");

        var resultado = await controller.ImportarPreview(archivo);

        Assert.False(Propiedad<bool>(Assert.IsType<JsonResult>(resultado).Value!, "success"));
    }
}
