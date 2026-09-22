using System.Text;
using ResQ.Application.Services;
using ResQ.Domain.Entities;
using ResQ.Infrastructure.Data;

namespace ResQ.Tests.Application;

public class AdjuntoServiceTests : IDisposable
{
    // Carpeta temporal por test: los adjuntos se escriben en disco de verdad.
    private readonly string _raiz = Path.Combine(Path.GetTempPath(), "resq-tests-" + Guid.NewGuid());

    public void Dispose()
    {
        if (Directory.Exists(_raiz)) Directory.Delete(_raiz, recursive: true);
    }

    private static MemoryStream Contenido(string texto) => new(Encoding.UTF8.GetBytes(texto));

    private async Task<(AdjuntoService Sut, int FormularioId, ResQDbContext Context)> Crear()
    {
        var context = TestDbContextFactory.Create();
        var formulario = new Formulario { NombreSolicitante = "s", MailSolicitante = "s", TelefonoSolicitante = "s", Altura = "1", CodigoPostal = "1" };
        context.Add(formulario);
        await context.SaveChangesAsync();
        return (new AdjuntoService(context, _raiz, new EncryptionService("clave-de-prueba-para-los-tests-32b")), formulario.Id, context);
    }

    [Fact]
    public async Task Dos_archivos_con_el_mismo_nombre_no_se_pisan()
    {
        var (sut, id, context) = await Crear();
        using var _ = context;

        await sut.GuardarAsync(id, "informe.pdf", 7, Contenido("primero"));
        await sut.GuardarAsync(id, "informe.pdf", 7, Contenido("segundo"));

        var adjuntos = context.Adjunto.ToList();
        Assert.Equal(2, adjuntos.Count);
        var contenidos = new List<string>();
        foreach (var a in adjuntos)
        {
            var archivo = await sut.ObtenerArchivoAsync(a.Id);
            Assert.NotNull(archivo);
            contenidos.Add(Encoding.UTF8.GetString(archivo!.Value.Contenido));
            Assert.Equal("informe.pdf", archivo.Value.Nombre);   // el nombre que se muestra no cambia
        }
        Assert.Contains("primero", contenidos);
        Assert.Contains("segundo", contenidos);
    }

    [Fact]
    public async Task Borrar_un_adjunto_no_borra_el_archivo_de_otro_con_el_mismo_nombre()
    {
        var (sut, id, context) = await Crear();
        using var _ = context;
        await sut.GuardarAsync(id, "foto.jpg", 3, Contenido("uno"));
        await sut.GuardarAsync(id, "foto.jpg", 3, Contenido("dos"));
        var (primero, segundo) = (context.Adjunto.First().Id, context.Adjunto.OrderBy(a => a.Id).Last().Id);

        await sut.EliminarAsync(primero);

        var restante = await sut.ObtenerArchivoAsync(segundo);
        Assert.NotNull(restante);
        Assert.Equal("dos", Encoding.UTF8.GetString(restante!.Value.Contenido));
    }

    [Fact]
    public async Task Los_archivos_quedan_dentro_de_la_carpeta_privada()
    {
        var (sut, id, context) = await Crear();
        using var _ = context;
        await sut.GuardarAsync(id, @"..\..\escape.pdf", 4, Contenido("hola"));

        Assert.Single(Directory.GetFiles(_raiz, "*.pdf", SearchOption.AllDirectories),
            f => Path.GetFullPath(f).StartsWith(Path.GetFullPath(_raiz)));
        Assert.NotNull(await sut.ObtenerArchivoAsync(context.Adjunto.Single().Id));
    }

    [Fact]
    public async Task Un_adjunto_inexistente_devuelve_null()
    {
        var (sut, _, context) = await Crear();
        using var __ = context;

        Assert.Null(await sut.ObtenerArchivoAsync(999));
    }
}
