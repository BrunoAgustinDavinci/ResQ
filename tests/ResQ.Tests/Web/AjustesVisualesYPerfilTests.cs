using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using ResQ.Application.Services;
using ResQ.Domain.Entities;
using ResQ.Infrastructure.Data;
using ResQ.Web.Controllers;
using ResQ.Web.Models;

namespace ResQ.Tests.Web;

/// <summary>Busqueda sin tildes, direccion del mapa y perfil que se refleja en el momento.</summary>
public class AjustesVisualesYPerfilTests
{
    // ------------------------------------------------------ normalizador
    [Theory]
    [InlineData("Sofía Gómez", "sofia gomez")]
    [InlineData("  MUÑOZ   Núñez ", "munoz nunez")]
    [InlineData("ÁÉÍÓÚ", "aeiou")]
    [InlineData(null, "")]
    public void Normaliza_sin_tildes_mayusculas_ni_espacios_de_mas(string? entrada, string esperado) =>
        Assert.Equal(esperado, NormalizadorTexto.Normalizar(entrada));

    [Theory]
    [InlineData("Sofía Gómez", "sofia", true)]
    [InlineData("Sofía Gómez", "GOMEZ", true)]
    [InlineData("Sofia Gomez", "sofía", true)]
    [InlineData("Sofía Gómez", "mateo", false)]
    [InlineData("Sofía Gómez", "", false)]
    [InlineData(null, "sofia", false)]
    public void Contiene_ignora_tildes_y_mayusculas(string? texto, string buscado, bool esperado) =>
        Assert.Equal(esperado, NormalizadorTexto.Contiene(texto, buscado));

    // ------------------------------------------------------ direccion
    [Theory]
    [InlineData("Mármol", "4072", "Mármol 4072, San Miguel, Buenos Aires, Argentina")]
    [InlineData("  Dr Angel Gallardo ", " 842 ", "Dr Angel Gallardo 842, San Miguel, Buenos Aires, Argentina")]
    [InlineData("Ruta 8", "S/N", "Ruta 8, San Miguel, Buenos Aires, Argentina")]
    [InlineData("Ruta 8", null, "Ruta 8, San Miguel, Buenos Aires, Argentina")]
    [InlineData("", "10", "")]
    [InlineData(null, "10", "")]
    public void La_direccion_para_geocodificar_no_lleva_parentesis_ni_codigo_postal(string? calle, string? altura, string esperado) =>
        Assert.Equal(esperado, DireccionGeocodificable.Armar(calle, altura));

    // ------------------------------------------------------ geocodificacion en vivo
    private sealed class GeoFalso : ResQ.Application.Interfaces.IGeocodificacionService
    {
        public string? Pedida { get; private set; }
        public (double Lat, double Lng)? Respuesta { get; set; } = (-34.55, -58.68);

        public Task<(double Lat, double Lng)?> GeocodificarAsync(string direccion)
        {
            Pedida = direccion;
            return Task.FromResult(Respuesta);
        }
    }

    private static T Propiedad<T>(object json, string nombre) =>
        (T)json.GetType().GetProperty(nombre)!.GetValue(json)!;

    [Fact]
    public async Task La_busqueda_en_vivo_usa_la_misma_direccion_que_el_guardado()
    {
        var geo = new GeoFalso();

        var json = Assert.IsType<JsonResult>(await new GeocodificacionController(geo).Buscar("Mármol", "4072")).Value!;

        Assert.Equal("Mármol 4072, San Miguel, Buenos Aires, Argentina", geo.Pedida);
        Assert.True(Propiedad<bool>(json, "ok"));
        Assert.Equal(-34.55, Propiedad<double>(json, "lat"));
    }

    [Fact]
    public async Task Si_no_encuentra_la_direccion_o_falta_la_calle_no_inventa_un_punto()
    {
        var geo = new GeoFalso { Respuesta = null };
        var controller = new GeocodificacionController(geo);

        Assert.False(Propiedad<bool>(Assert.IsType<JsonResult>(await controller.Buscar("Inexistente", "1")).Value!, "ok"));
        geo = new GeoFalso();
        Assert.False(Propiedad<bool>(Assert.IsType<JsonResult>(await new GeocodificacionController(geo).Buscar("", "1")).Value!, "ok"));
        Assert.Null(geo.Pedida);   // sin calle ni siquiera se pregunta
    }

    [Fact]
    public void La_busqueda_en_vivo_exige_sesion()
    {
        Assert.NotEmpty(typeof(GeocodificacionController).GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true));
    }

    // ------------------------------------------------------ perfil
    [Fact]
    public async Task Al_guardar_el_perfil_la_sesion_se_rehace_con_el_nombre_nuevo_y_conserva_su_configuracion()
    {
        var context = TestDbContextFactory.Create();
        context.Rol.Add(new Rol { Id = 3, Nombre = "Operador" });
        var usuario = new Usuario
        {
            Nombre = "Ana", Apellido = "Lopez", Mail = "ana@resq.org", Contraseña = "x", IdRol = 3, EmailVerificado = true
        };
        context.Usuario.Add(usuario);
        await context.SaveChangesAsync();

        var auth = new FakeAuthenticationService();
        var services = new ServiceCollection()
            .AddSingleton<Microsoft.AspNetCore.Authentication.IAuthenticationService>(auth)
            .BuildServiceProvider();
        var httpContext = new DefaultHttpContext { RequestServices = services };
        httpContext.Features.Set<ISessionFeature>(new FakeSessionFeature());
        httpContext.User = new ClaimsPrincipal(new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.NameIdentifier, usuario.Id.ToString()),
            new Claim(ClaimTypes.Name, "Ana Lopez"),
            new Claim(ClaimTypes.Role, "Operador")
        }, "TestAuth"));

        var controllerContext = new ControllerContext { HttpContext = httpContext };
        var controller = new PerfilController(
            new UsuarioService(context), new AuditoriaService(context), new NotificacionService(context),
            new FakeWebHostEnvironment(), NullLogger<PerfilController>.Instance)
        {
            ControllerContext = controllerContext,
            TempData = new TempDataDictionary(httpContext, new NoopTempDataProvider()),
            Url = new FakeUrlHelper(controllerContext)
        };

        var resultado = await controller.Index(new PerfilViewModel
        {
            Nombre = "Anita", Apellido = "Lopez Diaz", Mail = "ana@resq.org", NotificarPorMail = true, NotificarEnApp = true
        });

        Assert.IsType<RedirectToActionResult>(resultado);
        Assert.True(auth.SignInFueLlamado);
        Assert.Equal("Anita Lopez Diaz", auth.PrincipalRecibido!.FindFirst(ClaimTypes.Name)!.Value);
        Assert.Equal("Operador", auth.PrincipalRecibido.FindFirst(ClaimTypes.Role)!.Value);
        Assert.True(auth.PropiedadesRecibidas!.IsPersistent);   // no pasa de sesion persistente a una que se pierde al cerrar
    }
}
