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

/// <summary>
/// Cubre el segundo paso del flujo de MFA (AccountController.VerificarMFA):
/// codigo correcto, incorrecto, vencido y ya usado. Ver DT-01 en el plan de
/// seguimiento — es la prioridad 3 de cobertura acordada.
/// </summary>
public class AccountControllerMfaTests
{
    private static async Task<(Usuario usuario, TokenAutenticacion token, ResQDbContext context)> SembrarUsuarioYToken(
        string codigo, bool esValido, DateTime fechaExpiracion, bool debeCambiarContrasena = false)
    {
        var context = TestDbContextFactory.Create();

        context.Rol.Add(new Rol { Id = 1, Nombre = "Administrador" });
        var usuario = new Usuario
        {
            Nombre = "Laura",
            Apellido = "Fernández",
            Mail = "laura@resq.org",
            Contraseña = "hash",
            FechaDeIngreso = DateTime.Now,
            IdRol = 1,
            DebeCambiarContrasena = debeCambiarContrasena
        };
        context.Usuario.Add(usuario);
        await context.SaveChangesAsync();

        var token = new TokenAutenticacion
        {
            IdUsuario = usuario.Id,
            Token = codigo,
            TipoToken = "MFA",
            FechaGeneracion = DateTime.Now,
            FechaExpiracion = fechaExpiracion,
            EsValido = esValido
        };
        context.TokenAutenticacion.Add(token);
        await context.SaveChangesAsync();

        return (usuario, token, context);
    }

    private static (AccountController controller, FakeAuthenticationService auth) CrearController(
        ResQDbContext context, int? usuarioIdEnSesion)
    {
        var auth = new FakeAuthenticationService();
        var services = new ServiceCollection()
            .AddSingleton<Microsoft.AspNetCore.Authentication.IAuthenticationService>(auth)
            .BuildServiceProvider();

        var httpContext = new DefaultHttpContext { RequestServices = services };
        httpContext.Features.Set<ISessionFeature>(new FakeSessionFeature());
        if (usuarioIdEnSesion is int id)
        {
            httpContext.Session.SetString("MFA_UserId", id.ToString());
            httpContext.Session.SetString("MFA_RecordarMe", "false");
            httpContext.Session.SetString("MFA_ReturnUrl", "");
        }

        var controllerContext = new ControllerContext { HttpContext = httpContext };
        var controller = new AccountController(
            new UsuarioService(context),
            new TokenAutenticacionService(context, new EncryptionService("clave-de-prueba-para-los-tests-32b")),
            new AuditoriaService(context),
            new EmailService(new SmtpSettings()),
            NullLogger<AccountController>.Instance,
            new FakeWebHostEnvironment())
        {
            ControllerContext = controllerContext,
            TempData = new TempDataDictionary(httpContext, new NoopTempDataProvider()),
            Url = new FakeUrlHelper(controllerContext)
        };

        return (controller, auth);
    }

    [Fact]
    public void GET_sin_sesion_MFA_pendiente_redirige_a_Login()
    {
        var context = TestDbContextFactory.Create();
        var (controller, _) = CrearController(context, usuarioIdEnSesion: null);

        var resultado = controller.VerificarMFA();

        var redirect = Assert.IsType<RedirectToActionResult>(resultado);
        Assert.Equal("Login", redirect.ActionName);
    }

    [Fact]
    public async Task POST_con_codigo_correcto_inicia_sesion_y_consume_el_token()
    {
        var (usuario, token, context) = await SembrarUsuarioYToken(
            codigo: "123456", esValido: true, fechaExpiracion: DateTime.Now.AddMinutes(10));
        var (controller, auth) = CrearController(context, usuario.Id);

        var resultado = await controller.VerificarMFA("123456");

        var redirect = Assert.IsType<RedirectToActionResult>(resultado);
        Assert.Equal("Index", redirect.ActionName);
        Assert.Equal("Home", redirect.ControllerName);

        Assert.True(auth.SignInFueLlamado);
        Assert.Equal(usuario.Id.ToString(),
            auth.PrincipalRecibido!.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)!.Value);

        var tokenActualizado = context.TokenAutenticacion.Single(t => t.Id == token.Id);
        Assert.False(tokenActualizado.EsValido);
    }

    [Fact]
    public async Task POST_con_codigo_incorrecto_no_inicia_sesion_y_no_toca_el_token()
    {
        var (usuario, token, context) = await SembrarUsuarioYToken(
            codigo: "123456", esValido: true, fechaExpiracion: DateTime.Now.AddMinutes(10));
        var (controller, auth) = CrearController(context, usuario.Id);

        var resultado = await controller.VerificarMFA("000000");

        var view = Assert.IsType<ViewResult>(resultado);
        Assert.Equal("Código incorrecto o expirado.", view.ViewData["Error"]);
        Assert.False(auth.SignInFueLlamado);

        var tokenSinCambios = context.TokenAutenticacion.Single(t => t.Id == token.Id);
        Assert.True(tokenSinCambios.EsValido);
    }

    /// <summary>
    /// PWD-01: un usuario creado por un administrador tiene que elegir su
    /// propia contraseña antes de terminar de entrar, aunque el MFA ya haya
    /// verificado su identidad.
    /// </summary>
    [Fact]
    public async Task POST_con_codigo_correcto_y_contrasena_pendiente_no_inicia_sesion_todavia()
    {
        var (usuario, _, context) = await SembrarUsuarioYToken(
            codigo: "123456", esValido: true, fechaExpiracion: DateTime.Now.AddMinutes(10), debeCambiarContrasena: true);
        var (controller, auth) = CrearController(context, usuario.Id);

        var resultado = await controller.VerificarMFA("123456");

        var redirect = Assert.IsType<RedirectToActionResult>(resultado);
        Assert.Equal(nameof(AccountController.CambiarContrasenaObligatoria), redirect.ActionName);
        Assert.False(auth.SignInFueLlamado);
    }

    [Fact]
    public void GET_cambiar_contrasena_obligatoria_sin_sesion_pendiente_redirige_a_Login()
    {
        var context = TestDbContextFactory.Create();
        var (controller, _) = CrearController(context, usuarioIdEnSesion: null);

        var resultado = controller.CambiarContrasenaObligatoria();

        var redirect = Assert.IsType<RedirectToActionResult>(resultado);
        Assert.Equal("Login", redirect.ActionName);
    }

    [Fact]
    public async Task POST_cambiar_contrasena_obligatoria_con_contrasena_valida_completa_el_login()
    {
        var (usuario, _, context) = await SembrarUsuarioYToken(
            codigo: "123456", esValido: true, fechaExpiracion: DateTime.Now.AddMinutes(10), debeCambiarContrasena: true);
        var (controller, auth) = CrearController(context, usuario.Id);
        await controller.VerificarMFA("123456"); // deja la sesion en el paso pendiente (PWD_UserId)

        var resultado = await controller.CambiarContrasenaObligatoria(
            new CambiarContrasenaObligatoriaViewModel { Contrasena = "NuevaClave123", Repetir = "NuevaClave123" });

        var redirect = Assert.IsType<RedirectToActionResult>(resultado);
        Assert.Equal("Index", redirect.ActionName);
        Assert.Equal("Home", redirect.ControllerName);
        Assert.True(auth.SignInFueLlamado);

        var usuarioActualizado = context.Usuario.Single(u => u.Id == usuario.Id);
        Assert.False(usuarioActualizado.DebeCambiarContrasena);
    }

    [Fact]
    public async Task POST_cambiar_contrasena_obligatoria_con_contrasena_corta_no_inicia_sesion()
    {
        var (usuario, _, context) = await SembrarUsuarioYToken(
            codigo: "123456", esValido: true, fechaExpiracion: DateTime.Now.AddMinutes(10), debeCambiarContrasena: true);
        var (controller, auth) = CrearController(context, usuario.Id);
        await controller.VerificarMFA("123456");

        var resultado = await controller.CambiarContrasenaObligatoria(
            new CambiarContrasenaObligatoriaViewModel { Contrasena = "corta", Repetir = "corta" });

        Assert.IsType<ViewResult>(resultado);
        Assert.False(auth.SignInFueLlamado);
    }

    [Fact]
    public async Task POST_con_codigo_vencido_no_inicia_sesion()
    {
        var (usuario, _, context) = await SembrarUsuarioYToken(
            codigo: "123456", esValido: true, fechaExpiracion: DateTime.Now.AddMinutes(-1));
        var (controller, auth) = CrearController(context, usuario.Id);

        var resultado = await controller.VerificarMFA("123456");

        var view = Assert.IsType<ViewResult>(resultado);
        Assert.Equal("Código incorrecto o expirado.", view.ViewData["Error"]);
        Assert.False(auth.SignInFueLlamado);
    }

    [Fact]
    public async Task POST_con_codigo_ya_usado_no_inicia_sesion()
    {
        var (usuario, _, context) = await SembrarUsuarioYToken(
            codigo: "123456", esValido: false, fechaExpiracion: DateTime.Now.AddMinutes(10));
        var (controller, auth) = CrearController(context, usuario.Id);

        var resultado = await controller.VerificarMFA("123456");

        var view = Assert.IsType<ViewResult>(resultado);
        Assert.Equal("Código incorrecto o expirado.", view.ViewData["Error"]);
        Assert.False(auth.SignInFueLlamado);
    }
}
