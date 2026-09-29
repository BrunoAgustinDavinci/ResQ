using ResQ.Application.Services;
using ResQ.Domain.Entities;
using ResQ.Infrastructure.Data;

namespace ResQ.Tests.Application;

public class ComentarioServiceTests
{
    private static ComentarioService CrearSut(ResQDbContext context) =>
        new(context, new EncryptionService("clave-de-prueba-para-los-tests-32b"));

    /// <summary>Un caso y dos usuarios: autora y otra trabajadora.</summary>
    private static async Task<(int FormularioId, int Autora, int Otra)> Sembrar(ResQDbContext context)
    {
        var autora = new Usuario { Nombre = "María", Apellido = "González", Mail = "m@resq.org", Contraseña = "x", IdRol = 1 };
        var otra = new Usuario { Nombre = "Juan", Apellido = "Pérez", Mail = "j@resq.org", Contraseña = "x", IdRol = 1 };
        context.AddRange(autora, otra);
        var formulario = new Formulario { NombreSolicitante = "s", MailSolicitante = "s", TelefonoSolicitante = "s", Altura = "1", CodigoPostal = "1" };
        context.Add(formulario);
        await context.SaveChangesAsync();
        return (formulario.Id, autora.Id, otra.Id);
    }

    [Fact]
    public async Task Publicar_guarda_el_texto_encriptado_y_lo_devuelve_legible()
    {
        using var context = TestDbContextFactory.Create();
        var sut = CrearSut(context);
        var (formularioId, autora, _) = await Sembrar(context);

        var resultado = await sut.PublicarAsync(formularioId, autora, "  Visita realizada, la madre colabora.  ");

        Assert.True(resultado.Exito);
        Assert.DoesNotContain("madre", context.Comentario.Single().Texto);   // en la base, cifrado

        var comentario = Assert.Single(await sut.GetPorFormularioAsync(formularioId));
        Assert.Equal("Visita realizada, la madre colabora.", comentario.Texto);
        Assert.Equal("María González", comentario.Autor);
        Assert.Null(comentario.FechaEdicion);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Publicar_rechaza_un_comentario_vacio(string texto)
    {
        using var context = TestDbContextFactory.Create();
        var sut = CrearSut(context);
        var (formularioId, autora, _) = await Sembrar(context);

        var resultado = await sut.PublicarAsync(formularioId, autora, texto);

        Assert.False(resultado.Exito);
        Assert.Empty(context.Comentario);
    }

    [Fact]
    public async Task Publicar_rechaza_un_comentario_demasiado_largo()
    {
        using var context = TestDbContextFactory.Create();
        var sut = CrearSut(context);
        var (formularioId, autora, _) = await Sembrar(context);

        var resultado = await sut.PublicarAsync(formularioId, autora, new string('a', ComentarioService.LargoMaximo + 1));

        Assert.False(resultado.Exito);
    }

    [Fact]
    public async Task Solo_el_autor_puede_editar_su_comentario()
    {
        using var context = TestDbContextFactory.Create();
        var sut = CrearSut(context);
        var (formularioId, autora, otra) = await Sembrar(context);
        await sut.PublicarAsync(formularioId, autora, "Texto original");
        var id = context.Comentario.Single().Id;

        var ajena = await sut.EditarAsync(id, otra, "Texto cambiado por otra persona");
        Assert.False(ajena.Exito);
        Assert.Equal("Texto original", (await sut.GetPorFormularioAsync(formularioId)).Single().Texto);

        var propia = await sut.EditarAsync(id, autora, "Texto corregido");
        Assert.True(propia.Exito);
        var editado = (await sut.GetPorFormularioAsync(formularioId)).Single();
        Assert.Equal("Texto corregido", editado.Texto);
        Assert.NotNull(editado.FechaEdicion);
    }

    /// <summary>HIS-01: el texto anterior viaja en Descripcion para que HomeController
    /// pueda dejarlo en el historial (se pierde si no se devuelve acá).</summary>
    [Fact]
    public async Task Editar_devuelve_el_texto_anterior_para_el_historial()
    {
        using var context = TestDbContextFactory.Create();
        var sut = CrearSut(context);
        var (formularioId, autora, _) = await Sembrar(context);
        await sut.PublicarAsync(formularioId, autora, "Texto original");
        var id = context.Comentario.Single().Id;

        var resultado = await sut.EditarAsync(id, autora, "Texto nuevo");

        Assert.Equal("Texto original", resultado.Descripcion);
    }

    [Fact]
    public async Task Los_comentarios_se_listan_del_mas_viejo_al_mas_nuevo()
    {
        using var context = TestDbContextFactory.Create();
        var sut = CrearSut(context);
        var (formularioId, autora, otra) = await Sembrar(context);

        await sut.PublicarAsync(formularioId, autora, "primero");
        await sut.PublicarAsync(formularioId, otra, "segundo");

        Assert.Equal(new[] { "primero", "segundo" },
            (await sut.GetPorFormularioAsync(formularioId)).Select(c => c.Texto));
    }
}
