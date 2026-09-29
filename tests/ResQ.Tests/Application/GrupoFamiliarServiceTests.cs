using ResQ.Application.Services;
using ResQ.Domain.Entities;
using ResQ.Infrastructure.Data;

namespace ResQ.Tests.Application;

/// <summary>
/// FAM-01: casos familiares (hermanos) agrupados con GrupoFamiliar en vez de
/// vinculos por pares, para que 3 o mas hermanos no necesiten un vinculo por
/// cada combinacion.
/// </summary>
public class GrupoFamiliarServiceTests
{
    private static GrupoFamiliarService CrearSut(ResQDbContext context) =>
        new(context, new EncryptionService("clave-de-prueba-para-los-tests-32b"), new HistorialService(context, new EncryptionService("clave-de-prueba-para-los-tests-32b")));

    private static async Task<Formulario> Caso(ResQDbContext context, string nombre)
    {
        // HistorialService.GetPorFormularioAsync hace Include(Usuario), que con el
        // proveedor InMemory descarta la fila si esa FK requerida no tiene con que
        // resolverse (el mismo gotcha de FormularioServiceTests). Por eso el
        // usuario Id=1 usado en los tests de este archivo tiene que existir.
        if (!context.Usuario.Any())
        {
            context.Usuario.Add(new Usuario
            {
                Nombre = "Trabajadora", Apellido = "Social", Mail = "ts@resq.org",
                Contraseña = "x", IdRol = 1
            });
            await context.SaveChangesAsync();
        }

        var f = new Formulario
        {
            NombreSolicitante = "s", MailSolicitante = "s", TelefonoSolicitante = "s",
            Altura = "1", CodigoPostal = "1", NombreMenor = nombre
        };
        context.Add(f);
        await context.SaveChangesAsync();
        return f;
    }

    [Fact]
    public async Task Vincular_dos_casos_sin_grupo_crea_uno_nuevo_y_los_hace_hermanos()
    {
        using var context = TestDbContextFactory.Create();
        var sut = CrearSut(context);
        var a = await Caso(context, "Ana");
        var b = await Caso(context, "Beto");

        var resultado = await sut.VincularAsync(a.Id, b.Id, usuarioActualId: 1);

        Assert.True(resultado.Exito);
        var hermanosDeA = await sut.GetHermanosAsync(a.Id);
        Assert.Equal(new[] { "Beto" }, hermanosDeA.Select(h => h.NombreMenor));
        var hermanosDeB = await sut.GetHermanosAsync(b.Id);
        Assert.Equal(new[] { "Ana" }, hermanosDeB.Select(h => h.NombreMenor));
    }

    [Fact]
    public async Task Vincular_un_tercer_caso_lo_suma_al_grupo_existente()
    {
        using var context = TestDbContextFactory.Create();
        var sut = CrearSut(context);
        var a = await Caso(context, "Ana");
        var b = await Caso(context, "Beto");
        var c = await Caso(context, "Caro");
        await sut.VincularAsync(a.Id, b.Id, usuarioActualId: 1);

        var resultado = await sut.VincularAsync(a.Id, c.Id, usuarioActualId: 1);

        Assert.True(resultado.Exito);
        var hermanosDeB = (await sut.GetHermanosAsync(b.Id)).Select(h => h.NombreMenor).OrderBy(n => n);
        Assert.Equal(new[] { "Ana", "Caro" }, hermanosDeB);
        var hermanosDeC = (await sut.GetHermanosAsync(c.Id)).Select(h => h.NombreMenor).OrderBy(n => n);
        Assert.Equal(new[] { "Ana", "Beto" }, hermanosDeC);
    }

    [Fact]
    public async Task Vincular_dos_casos_ya_hermanos_no_falla_ni_duplica()
    {
        using var context = TestDbContextFactory.Create();
        var sut = CrearSut(context);
        var a = await Caso(context, "Ana");
        var b = await Caso(context, "Beto");
        await sut.VincularAsync(a.Id, b.Id, usuarioActualId: 1);

        var resultado = await sut.VincularAsync(a.Id, b.Id, usuarioActualId: 1);

        Assert.True(resultado.Exito);
        Assert.Single(await sut.GetHermanosAsync(a.Id));
    }

    [Fact]
    public async Task No_se_puede_vincular_un_caso_consigo_mismo()
    {
        using var context = TestDbContextFactory.Create();
        var sut = CrearSut(context);
        var a = await Caso(context, "Ana");

        var resultado = await sut.VincularAsync(a.Id, a.Id, usuarioActualId: 1);

        Assert.False(resultado.Exito);
    }

    [Fact]
    public async Task No_se_pueden_fusionar_dos_grupos_familiares_distintos()
    {
        using var context = TestDbContextFactory.Create();
        var sut = CrearSut(context);
        var a = await Caso(context, "Ana");
        var b = await Caso(context, "Beto");
        var c = await Caso(context, "Caro");
        var d = await Caso(context, "Dani");
        await sut.VincularAsync(a.Id, b.Id, usuarioActualId: 1);
        await sut.VincularAsync(c.Id, d.Id, usuarioActualId: 1);

        var resultado = await sut.VincularAsync(a.Id, c.Id, usuarioActualId: 1);

        Assert.False(resultado.Exito);
        Assert.Single(await sut.GetHermanosAsync(a.Id));   // sigue como estaba
        Assert.Single(await sut.GetHermanosAsync(c.Id));
    }

    [Fact]
    public async Task Un_caso_sin_grupo_no_tiene_hermanos()
    {
        using var context = TestDbContextFactory.Create();
        var sut = CrearSut(context);
        var a = await Caso(context, "Ana");

        Assert.Empty(await sut.GetHermanosAsync(a.Id));
    }

    [Fact]
    public async Task Desvincular_con_mas_de_un_hermano_restante_deja_el_grupo_intacto()
    {
        using var context = TestDbContextFactory.Create();
        var sut = CrearSut(context);
        var a = await Caso(context, "Ana");
        var b = await Caso(context, "Beto");
        var c = await Caso(context, "Caro");
        await sut.VincularAsync(a.Id, b.Id, usuarioActualId: 1);
        await sut.VincularAsync(a.Id, c.Id, usuarioActualId: 1);

        await sut.DesvincularAsync(a.Id, usuarioActualId: 1);

        Assert.Empty(await sut.GetHermanosAsync(a.Id));
        Assert.Single(await sut.GetHermanosAsync(b.Id));
        Assert.Equal("Caro", (await sut.GetHermanosAsync(b.Id)).Single().NombreMenor);
    }

    [Fact]
    public async Task Desvincular_con_un_solo_hermano_restante_disuelve_el_grupo()
    {
        using var context = TestDbContextFactory.Create();
        var sut = CrearSut(context);
        var a = await Caso(context, "Ana");
        var b = await Caso(context, "Beto");
        await sut.VincularAsync(a.Id, b.Id, usuarioActualId: 1);

        await sut.DesvincularAsync(a.Id, usuarioActualId: 1);

        Assert.Empty(await sut.GetHermanosAsync(a.Id));
        Assert.Empty(await sut.GetHermanosAsync(b.Id));
        Assert.Empty(context.GrupoFamiliar);
    }

    [Fact]
    public async Task Desvincular_un_caso_sin_grupo_devuelve_error()
    {
        using var context = TestDbContextFactory.Create();
        var sut = CrearSut(context);
        var a = await Caso(context, "Ana");

        var resultado = await sut.DesvincularAsync(a.Id, usuarioActualId: 1);

        Assert.False(resultado.Exito);
    }

    [Fact]
    public async Task Vincular_deja_constancia_en_el_historial_de_ambos_casos()
    {
        using var context = TestDbContextFactory.Create();
        var sut = CrearSut(context);
        var a = await Caso(context, "Ana");
        var b = await Caso(context, "Beto");

        await sut.VincularAsync(a.Id, b.Id, usuarioActualId: 1);

        Assert.NotEmpty(await new HistorialService(context, new EncryptionService("clave-de-prueba-para-los-tests-32b")).GetPorFormularioAsync(a.Id));
        Assert.NotEmpty(await new HistorialService(context, new EncryptionService("clave-de-prueba-para-los-tests-32b")).GetPorFormularioAsync(b.Id));
    }
}
