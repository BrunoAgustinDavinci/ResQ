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

/// <summary>Importacion del Excel del Google Form: validacion de filas y carga como pendientes.</summary>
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

    // ------------------------------------------------------------ importar
    private static byte[] Excel(string area = "Escuela Primaria")
    {
        using var workbook = new XLWorkbook();
        var hoja = workbook.Worksheets.Add("Respuestas de formulario 1");
        var encabezados = new[]
        {
            "Marca temporal", "Correo", "Apellido y Nombre del niño/a", "DNI", "Fecha de Nacimiento*", "Calle", "Numero",
            "GRUPO Nº1: SALUD", "¿Requiere mesa de articulación?", "Área que solicita el ingreso a la DDA*",
            "Apellido y nombre del/la solicitante*", "Teléfono de contacto"
        };
        for (var c = 0; c < encabezados.Length; c++) hoja.Cell(1, c + 1).Value = encabezados[c];

        void Fila(int r, string dni, string numero)
        {
            hoja.Cell(r, 1).Value = new DateTime(2026, 10, 5, 19, 43, 0);
            hoja.Cell(r, 2).Value = "a@b.com";
            hoja.Cell(r, 3).Value = "Mario Gutierrez";
            hoja.Cell(r, 4).Value = dni;
            hoja.Cell(r, 5).Value = DateTime.Today.AddYears(-6);
            hoja.Cell(r, 6).Value = "Dr Angel Gallardo";
            hoja.Cell(r, 7).Value = numero;
            hoja.Cell(r, 8).Value = "SIN PROBLEMAS DE SALUD.";
            hoja.Cell(r, 9).Value = "No";
            hoja.Cell(r, 10).Value = area;
            hoja.Cell(r, 11).Value = "Alberto Martinez";
            hoja.Cell(r, 12).Value = "1130221838";
        }
        Fila(2, "80569754", "842");
        Fila(3, "80569755", "sin numero");   // fila invalida

        using var stream = new MemoryStream();
        workbook.SaveAs(stream);
        return stream.ToArray();
    }

    private static async Task<(FormularioController Controller, ResQDbContext Context)> Armar()
    {
        var context = TestDbContextFactory.Create();
        var estado = new Estado { Nombre = "Sin asignar", EsInicial = true };
        var escuela = new Entidad { Nombre = "Escuela Primaria N° 5" };
        var generica = new Entidad { Nombre = "Entidad Genérica", EsGenerica = true };
        var grupo = new Grupo { Nombre = "Salud" };
        context.AddRange(estado, escuela, generica, grupo);
        await context.SaveChangesAsync();
        context.Criterio.Add(new Criterio { IdGrupo = grupo.Id, Descripcion = "SIN PROBLEMAS DE SALUD." });
        await context.SaveChangesAsync();

        var enc = new EncryptionService(Clave);
        var formularios = new FormularioService(context, enc, new FakeGeocodificacionService());
        var externos = new FormularioExternoService(
            context, enc, formularios, new NotificacionService(context),
            new EmailService(new SmtpSettings()), NullLogger<FormularioExternoService>.Instance);

        var controller = new FormularioController(
            NullLogger<FormularioController>.Instance, formularios, new ImportacionService(),
            new CatalogoService(context), externos)
        {
            ControllerContext = new ControllerContext { HttpContext = new DefaultHttpContext() }
        };
        return (controller, context);
    }

    private static IFormFile Archivo(byte[] contenido) =>
        new FormFile(new MemoryStream(contenido), 0, contenido.Length, "archivo", "respuestas.xlsx");

    private static T Propiedad<T>(object json, string nombre) =>
        (T)json.GetType().GetProperty(nombre)!.GetValue(json)!;

    [Fact]
    public async Task Importar_carga_las_filas_validas_como_pendientes_y_lista_las_invalidas()
    {
        var (controller, context) = await Armar();

        var json = Assert.IsType<JsonResult>(await controller.ImportarArchivo(Archivo(Excel()))).Value!;

        Assert.True(Propiedad<bool>(json, "success"));
        Assert.Equal(1, Propiedad<int>(json, "cargados"));
        var omitido = Assert.Single(Propiedad<List<string>>(json, "omitidos"));
        Assert.StartsWith("Fila 3:", omitido);

        var pendiente = context.FormularioExterno.Single();
        Assert.Equal(FormularioExterno.OrigenImportacion, pendiente.Origen);
        Assert.Equal(FormularioExterno.EstadoPendiente, pendiente.Estado);
        Assert.Equal(new DateTime(2026, 10, 5, 19, 43, 0), pendiente.FechaEnvio);
        Assert.Equal(context.Entidad.Single(e => !e.EsGenerica).Id, pendiente.EntidadId);
        Assert.StartsWith("ENC:", pendiente.MailSolicitante);
        Assert.Single(context.FormularioExternoCriterio);
        Assert.Empty(context.Formulario);   // la importacion no crea casos: eso lo hace la Bandeja al aceptar
    }

    [Fact]
    public async Task Los_avisos_de_la_importacion_viajan_con_el_pendiente()
    {
        var (controller, context) = await Armar();

        await controller.ImportarArchivo(Archivo(Excel(area: "Club de barrio")));

        var pendiente = context.FormularioExterno.Single();
        Assert.Equal(context.Entidad.Single(e => e.EsGenerica).Id, pendiente.EntidadId);
        Assert.StartsWith("ENC:", pendiente.Avisos);
    }

    [Fact]
    public async Task El_codigo_postal_de_lo_importado_queda_en_el_valor_por_defecto()
    {
        var (controller, context) = await Armar();
        var enc = new EncryptionService(Clave);

        await controller.ImportarArchivo(Archivo(Excel()));

        Assert.Equal(ValidacionImportacion.CodigoPostalPorDefecto, enc.Decrypt(context.FormularioExterno.Single().CodigoPostal));
    }

    [Fact]
    public async Task Un_archivo_que_no_es_xlsx_se_rechaza()
    {
        var (controller, context) = await Armar();
        var archivo = new FormFile(new MemoryStream(new byte[] { 1 }), 0, 1, "archivo", "datos.csv");

        var json = Assert.IsType<JsonResult>(await controller.ImportarArchivo(archivo)).Value!;

        Assert.False(Propiedad<bool>(json, "success"));
        Assert.Empty(context.FormularioExterno);
    }

    [Fact]
    public void El_alta_manual_ya_no_existe_y_la_importacion_exige_token()
    {
        var tipo = typeof(FormularioController);

        Assert.DoesNotContain(tipo.GetMethods(), m => m.Name is "Create" or "ImportarPreview" or "ImportarConfirmar");
        Assert.NotEmpty(tipo.GetMethod(nameof(FormularioController.ImportarArchivo))!
            .GetCustomAttributes(typeof(ValidateAntiForgeryTokenAttribute), inherit: true));
    }
}
