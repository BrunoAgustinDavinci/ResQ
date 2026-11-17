using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using ResQ.Application.Services;
using ResQ.Domain.Common;
using ResQ.Domain.Entities;
using ResQ.Infrastructure.Data;
using ResQ.Web.Controllers;
using ResQ.Web.Models;

namespace ResQ.Tests.Web;

/// <summary>FIL-01 (filtro por grupo de evaluacion) y NAV-01 (autocompletado del buscador).</summary>
public class FiltroYBuscadorTests
{
    private const string Clave = "clave-de-prueba-para-los-tests-32b";

    internal sealed record Mundo(
        ResQDbContext Context, Usuario Ana, Usuario Beto, Formulario CasoDeAna, Formulario CasoDeBeto, Grupo Salud, Grupo Educacion);

    internal static async Task<Mundo> Sembrar()
    {
        var context = TestDbContextFactory.Create();
        var estado = new Estado { Nombre = "Nuevo" };
        var prioridad = new Prioridad { Nombre = "Alto", Descripcion = "d" };
        var entidad = new Entidad { Nombre = "Escuela" };
        var ana = new Usuario { Nombre = "Ana", Apellido = "R", Mail = "ana@resq.org", Contraseña = "x", IdRol = 1 };
        var beto = new Usuario { Nombre = "Beto", Apellido = "O", Mail = "beto@resq.org", Contraseña = "x", IdRol = 1 };
        var salud = new Grupo { Nombre = "Salud" };
        var educacion = new Grupo { Nombre = "Educación" };
        context.AddRange(estado, prioridad, entidad, ana, beto, salud, educacion);
        await context.SaveChangesAsync();

        Formulario Caso(Usuario responsable, string menor) => new()
        {
            NombreSolicitante = "s", MailSolicitante = "s", TelefonoSolicitante = "s", Altura = "1", CodigoPostal = "1",
            NombreMenor = new EncryptionService(Clave).Encrypt(menor),
            IdEstado = estado.Id, IdPrioridad = prioridad.Id, EntidadId = entidad.Id, IdUsuarioResponsable = responsable.Id
        };
        var deAna = Caso(ana, "Sofía Gómez");
        var deBeto = Caso(beto, "Mateo Fernández");
        context.AddRange(deAna, deBeto);
        await context.SaveChangesAsync();

        var sinProblemasSalud = new Criterio { IdGrupo = salud.Id, Descripcion = "SIN PROBLEMAS DE SALUD." };
        var desercion = new Criterio { IdGrupo = educacion.Id, Descripcion = "Riesgo de deserción escolar." };
        var controles = new Criterio { IdGrupo = salud.Id, Descripcion = "Ausencia de controles médicos." };
        context.AddRange(sinProblemasSalud, desercion, controles);
        await context.SaveChangesAsync();

        // Ana: sin problemas de salud + deserción. Beto: controles medicos atrasados.
        context.FormularioCriterio.AddRange(
            new FormularioCriterio { IdFormulario = deAna.Id, IdCriterio = sinProblemasSalud.Id },
            new FormularioCriterio { IdFormulario = deAna.Id, IdCriterio = desercion.Id },
            new FormularioCriterio { IdFormulario = deBeto.Id, IdCriterio = controles.Id });
        await context.SaveChangesAsync();

        return new Mundo(context, ana, beto, deAna, deBeto, salud, educacion);
    }

    internal static HomeController CrearController(ResQDbContext context, Usuario usuario, string rol)
    {
        var services = new ServiceCollection()
            .AddSingleton<Microsoft.AspNetCore.Mvc.ViewFeatures.ITempDataProvider, NoopTempDataProvider>()
            .AddSingleton<Microsoft.AspNetCore.Mvc.ViewFeatures.ITempDataDictionaryFactory, Microsoft.AspNetCore.Mvc.ViewFeatures.TempDataDictionaryFactory>()
            .BuildServiceProvider();
        var httpContext = new DefaultHttpContext { RequestServices = services };
        httpContext.Features.Set<ISessionFeature>(new FakeSessionFeature());
        httpContext.User = new ClaimsPrincipal(new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.NameIdentifier, usuario.Id.ToString()),
            new Claim(ClaimTypes.Email, usuario.Mail),
            new Claim(ClaimTypes.Name, usuario.NombreCompleto),
            new Claim(ClaimTypes.Role, rol)
        }, "TestAuth"));

        var enc = new EncryptionService(Clave);
        return new HomeController(
            NullLogger<HomeController>.Instance,
            new FormularioService(context, enc, new FakeGeocodificacionService()),
            new CatalogoService(context),
            new AdjuntoService(context, Path.GetTempPath(), enc),
            new HistorialService(context, enc),
            new ComentarioService(context, enc),
            new TurnoService(context, enc),
            new NotificacionService(context),
            new UsuarioService(context),
            new GrupoFamiliarService(context, enc, new HistorialService(context, enc)))
        {
            ControllerContext = new ControllerContext { HttpContext = httpContext }
        };
    }

    private static IEnumerable<int> IdsMostrados(IActionResult resultado) =>
        ((HomeIndexViewModel)((ViewResult)resultado).Model!).Situaciones.Select(s => s.Id);

    // ---------------------------------------------------------------- FIL-01
    [Fact]
    public async Task El_servicio_marca_solo_los_grupos_con_problemas_y_no_los_sin_problemas()
    {
        var m = await Sembrar();
        var sut = new FormularioService(m.Context, new EncryptionService(Clave), new FakeGeocodificacionService());

        var ana = await sut.GetByIdAsync(m.CasoDeAna.Id);

        Assert.Equal(new[] { m.Educacion.Id }, ana!.GruposConProblemas);   // Salud solo tiene "SIN PROBLEMAS"
    }

    [Fact]
    public async Task Filtrar_por_grupo_deja_los_casos_con_algun_criterio_de_ese_grupo()
    {
        var m = await Sembrar();
        var controller = CrearController(m.Context, m.Ana, RolesSistema.Supervisor);

        var educacion = IdsMostrados(await controller.Index(null, null, null, null, grupoIds: new[] { m.Educacion.Id }));
        var salud = IdsMostrados(await controller.Index(null, null, null, null, grupoIds: new[] { m.Salud.Id }));
        var todos = IdsMostrados(await controller.Index(null, null, null, null));

        Assert.Equal(new[] { m.CasoDeAna.Id }, educacion);
        Assert.Equal(new[] { m.CasoDeBeto.Id }, salud);   // Ana tiene "sin problemas de salud": no cuenta
        Assert.Equal(2, todos.Count());
    }

    [Fact]
    public async Task La_pantalla_ofrece_los_grupos_y_recuerda_el_elegido()
    {
        var m = await Sembrar();
        var controller = CrearController(m.Context, m.Ana, RolesSistema.Supervisor);

        var vm = (HomeIndexViewModel)((ViewResult)await controller.Index(null, null, null, null, new[] { m.Salud.Id })).Model!;

        Assert.Equal(new[] { m.Salud.Id }, vm.GrupoIds);
        Assert.Equal(new[] { "Educación", "Salud" }.Order(), vm.Grupos.Select(g => g.Nombre).Order());
    }

    // ---------------------------------------------------------------- NAV-01
    private static IEnumerable<dynamic> Resultados(IActionResult resultado) =>
        ((IEnumerable<object>)((JsonResult)resultado).Value!).Select(o => (dynamic)new Fila(o)).ToList();

    private sealed class Fila
    {
        private readonly object _o;
        public Fila(object o) => _o = o;
        public string Numero => (string)_o.GetType().GetProperty("numero")!.GetValue(_o)!;
        public string Nombre => (string)_o.GetType().GetProperty("nombre")!.GetValue(_o)!;
        public Guid Codigo => (Guid)_o.GetType().GetProperty("codigo")!.GetValue(_o)!;
    }

    [Fact]
    public async Task El_autocompletado_busca_por_nombre_y_por_numero_de_situacion()
    {
        var m = await Sembrar();
        var controller = CrearController(m.Context, m.Ana, RolesSistema.Supervisor);

        var porNombre = Resultados(await controller.BuscarSituaciones("sofía")).Single();
        var porNumero = Resultados(await controller.BuscarSituaciones($"SIT-{m.CasoDeBeto.Id:D3}")).Single();

        Assert.Equal($"#SIT-{m.CasoDeAna.Id:D3}", porNombre.Numero);
        Assert.Equal("Sofía Gómez", porNombre.Nombre);
        Assert.Equal(m.CasoDeAna.Codigo, porNombre.Codigo);   // se abre por el codigo, no por el id (SEC-02)
        Assert.Equal("Mateo Fernández", porNumero.Nombre);
    }

    [Theory]
    [InlineData("sofia")]
    [InlineData("SOFÍA")]
    [InlineData("gomez")]
    [InlineData("GÓMEZ")]
    public async Task La_busqueda_ignora_tildes_y_mayusculas_en_el_autocompletado_y_en_la_pantalla(string texto)
    {
        var m = await Sembrar();
        var controller = CrearController(m.Context, m.Ana, RolesSistema.Supervisor);

        Assert.Single(Resultados(await controller.BuscarSituaciones(texto)));
        Assert.Equal(new[] { m.CasoDeAna.Id }, IdsMostrados(await controller.Index(texto, null, null, null)));
    }

    [Fact]
    public async Task Un_operador_solo_encuentra_sus_casos_en_el_autocompletado()
    {
        var m = await Sembrar();
        var operador = CrearController(m.Context, m.Beto, RolesSistema.Operador);

        Assert.Empty(Resultados(await operador.BuscarSituaciones("Sofía")));      // es de Ana
        Assert.Single(Resultados(await operador.BuscarSituaciones("Mateo")));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("a")]
    public async Task Con_menos_de_dos_letras_no_busca_nada(string? texto)
    {
        var m = await Sembrar();
        var controller = CrearController(m.Context, m.Ana, RolesSistema.Supervisor);

        Assert.Empty(Resultados(await controller.BuscarSituaciones(texto)));
    }

    [Fact]
    public async Task Devuelve_como_mucho_ocho_sugerencias()
    {
        var m = await Sembrar();
        for (var i = 0; i < 12; i++)
            m.Context.Formulario.Add(new Formulario
            {
                NombreSolicitante = "s", MailSolicitante = "s", TelefonoSolicitante = "s", Altura = "1", CodigoPostal = "1",
                NombreMenor = new EncryptionService(Clave).Encrypt($"Repetido {i}"),
                IdEstado = m.CasoDeAna.IdEstado, IdPrioridad = m.CasoDeAna.IdPrioridad,
                EntidadId = m.CasoDeAna.EntidadId, IdUsuarioResponsable = m.Ana.Id
            });
        await m.Context.SaveChangesAsync();
        var controller = CrearController(m.Context, m.Ana, RolesSistema.Supervisor);

        Assert.Equal(8, Resultados(await controller.BuscarSituaciones("Repetido")).Count());
    }
}
