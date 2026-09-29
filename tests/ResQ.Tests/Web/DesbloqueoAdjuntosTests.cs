using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using ResQ.Application.Services;
using ResQ.Domain.Entities;
using ResQ.Infrastructure.Data;
using ResQ.Web.Controllers;
using System.Security.Claims;

namespace ResQ.Tests.Web;

/// <summary>
/// SEG-03: los adjuntos quedan bloqueados hasta que el usuario reingresa su
/// contraseña. El desbloqueo dura 15 minutos, por sesion.
/// </summary>
public class DesbloqueoAdjuntosTests
{
    private const string Clave = "clave-de-prueba-para-los-tests-32b";

    private static async Task<(Usuario usuario, ResQDbContext context)> SembrarUsuario()
    {
        var context = TestDbContextFactory.Create();
        var usuario = new Usuario
        {
            Nombre = "Laura", Apellido = "Fernández", Mail = "laura@resq.org",
            Contraseña = BCrypt.Net.BCrypt.HashPassword("MiClave123"),
            FechaDeIngreso = DateTime.Now, IdRol = 1
        };
        context.Usuario.Add(usuario);
        await context.SaveChangesAsync();
        return (usuario, context);
    }

    private static HomeController CrearController(ResQDbContext context, Usuario usuario, ISession? sesionCompartida = null)
    {
        var services = new ServiceCollection().BuildServiceProvider();
        var httpContext = new DefaultHttpContext { RequestServices = services };
        httpContext.Features.Set<ISessionFeature>(new FakeSessionFeature { Session = sesionCompartida ?? new FakeSession() });
        httpContext.User = new ClaimsPrincipal(new ClaimsIdentity(new[]
        {
            new Claim(ClaimTypes.NameIdentifier, usuario.Id.ToString()),
            new Claim(ClaimTypes.Email, usuario.Mail),
            new Claim(ClaimTypes.Name, usuario.NombreCompleto)
        }, "TestAuth"));

        return new HomeController(
            NullLogger<HomeController>.Instance,
            new FormularioService(context, new EncryptionService(Clave), new FakeGeocodificacionService()),
            new CatalogoService(context),
            new AdjuntoService(context, Path.GetTempPath(), new EncryptionService(Clave)),
            new HistorialService(context, new EncryptionService(Clave)),
            new ComentarioService(context, new EncryptionService(Clave)),
            new TurnoService(context, new EncryptionService(Clave)),
            new NotificacionService(context),
            new UsuarioService(context),
            new GrupoFamiliarService(context, new EncryptionService(Clave), new HistorialService(context, new EncryptionService(Clave))))
        {
            ControllerContext = new ControllerContext { HttpContext = httpContext }
        };
    }

    [Fact]
    public async Task Los_adjuntos_arrancan_bloqueados()
    {
        var (usuario, context) = await SembrarUsuario();
        var controller = CrearController(context, usuario);

        var resultado = await controller.DescargarAdjunto(1);

        var estado = Assert.IsType<ObjectResult>(resultado);
        Assert.Equal(403, estado.StatusCode);
    }

    [Fact]
    public async Task Con_la_contrasena_correcta_se_desbloquean()
    {
        var (usuario, context) = await SembrarUsuario();
        var sesion = new FakeSession();
        var controller = CrearController(context, usuario, sesion);

        var resultado = await controller.DesbloquearAdjuntos("MiClave123");

        var json = Assert.IsType<JsonResult>(resultado);
        Assert.True((bool)json.Value!.GetType().GetProperty("success")!.GetValue(json.Value)!);
    }

    [Fact]
    public async Task Con_la_contrasena_incorrecta_no_se_desbloquean()
    {
        var (usuario, context) = await SembrarUsuario();
        var sesion = new FakeSession();
        var controllerDesbloqueo = CrearController(context, usuario, sesion);
        await controllerDesbloqueo.DesbloquearAdjuntos("ClaveIncorrecta");

        var controllerDescarga = CrearController(context, usuario, sesion);
        var resultado = await controllerDescarga.DescargarAdjunto(1);

        var estado = Assert.IsType<ObjectResult>(resultado);
        Assert.Equal(403, estado.StatusCode);
    }

    [Fact]
    public async Task Una_vez_desbloqueado_se_puede_descargar_el_adjunto_en_esa_sesion()
    {
        var (usuario, context) = await SembrarUsuario();
        // Estado/Prioridad/Entidad son FK requeridas: sin sembrarlas, el Include
        // de GetByIdAsync descarta la fila en el proveedor InMemory (ver
        // FormularioServiceTests.SembrarDtoDeAlta), y el chequeo de acceso de
        // SEC-01 la trataria como inexistente.
        var estado = new Estado { Nombre = "Nuevo" };
        var prioridad = new Prioridad { Nombre = "Alto", Descripcion = "d" };
        var entidad = new Entidad { Nombre = "Escuela" };
        context.AddRange(estado, prioridad, entidad);
        await context.SaveChangesAsync();
        var formulario = new Formulario
        {
            NombreSolicitante = "s", MailSolicitante = "s", TelefonoSolicitante = "s", Altura = "1", CodigoPostal = "1",
            IdUsuarioResponsable = usuario.Id, IdEstado = estado.Id, IdPrioridad = prioridad.Id, EntidadId = entidad.Id
        };
        context.Add(formulario);
        await context.SaveChangesAsync();
        var raiz = Path.Combine(Path.GetTempPath(), "resq-lock-" + Guid.NewGuid());
        var adjuntoService = new AdjuntoService(context, raiz, new EncryptionService(Clave));
        await adjuntoService.GuardarAsync(formulario.Id, "informe.pdf", 4, new MemoryStream(new byte[] { 1, 2, 3, 4 }));
        var adjuntoId = context.Adjunto.Single().Id;

        var sesion = new FakeSession();
        await CrearController(context, usuario, sesion).DesbloquearAdjuntos("MiClave123");

        var controller = new HomeController(
            NullLogger<HomeController>.Instance,
            new FormularioService(context, new EncryptionService(Clave), new FakeGeocodificacionService()),
            new CatalogoService(context),
            adjuntoService,
            new HistorialService(context, new EncryptionService(Clave)),
            new ComentarioService(context, new EncryptionService(Clave)),
            new TurnoService(context, new EncryptionService(Clave)),
            new NotificacionService(context),
            new UsuarioService(context),
            new GrupoFamiliarService(context, new EncryptionService(Clave), new HistorialService(context, new EncryptionService(Clave))))
        {
            ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = new ClaimsPrincipal(new ClaimsIdentity(new[]
                {
                    new Claim(ClaimTypes.NameIdentifier, usuario.Id.ToString()),
                    new Claim(ClaimTypes.Email, usuario.Mail)
                }, "TestAuth")) }
            }
        };
        controller.ControllerContext.HttpContext.Features.Set<ISessionFeature>(new FakeSessionFeature { Session = sesion });

        var resultado = await controller.DescargarAdjunto(adjuntoId);

        Assert.IsType<FileContentResult>(resultado);
        Directory.Delete(raiz, recursive: true);
    }

    [Fact]
    public async Task Sin_mail_en_la_sesion_no_se_puede_desbloquear()
    {
        var (usuario, context) = await SembrarUsuario();
        var services = new ServiceCollection().BuildServiceProvider();
        var httpContext = new DefaultHttpContext { RequestServices = services };
        httpContext.Features.Set<ISessionFeature>(new FakeSessionFeature());
        httpContext.User = new ClaimsPrincipal(new ClaimsIdentity()); // sin claims

        var controller = new HomeController(
            NullLogger<HomeController>.Instance,
            new FormularioService(context, new EncryptionService(Clave), new FakeGeocodificacionService()),
            new CatalogoService(context),
            new AdjuntoService(context, Path.GetTempPath(), new EncryptionService(Clave)),
            new HistorialService(context, new EncryptionService(Clave)),
            new ComentarioService(context, new EncryptionService(Clave)),
            new TurnoService(context, new EncryptionService(Clave)),
            new NotificacionService(context),
            new UsuarioService(context),
            new GrupoFamiliarService(context, new EncryptionService(Clave), new HistorialService(context, new EncryptionService(Clave))))
        {
            ControllerContext = new ControllerContext { HttpContext = httpContext }
        };

        var resultado = await controller.DesbloquearAdjuntos("cualquiera");

        var json = Assert.IsType<JsonResult>(resultado);
        Assert.False((bool)json.Value!.GetType().GetProperty("success")!.GetValue(json.Value)!);
    }
}
