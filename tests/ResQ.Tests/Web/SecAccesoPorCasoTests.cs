using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using ResQ.Application.DTOs;
using ResQ.Application.Services;
using ResQ.Domain.Common;
using ResQ.Domain.Entities;
using ResQ.Infrastructure.Data;
using ResQ.Web.Controllers;
using ResQ.Web.Models;

namespace ResQ.Tests.Web;

/// <summary>
/// SEC-01: un operador solo puede ver y operar los casos que tiene asignados.
/// Administrador y Supervisor no tienen esa restricción.
/// </summary>
public class SecAccesoPorCasoTests
{
    private const string Clave = "clave-de-prueba-para-los-tests-32b";

    private static async Task<(Formulario caso, Usuario responsable, Usuario otro, ResQDbContext context)> Sembrar()
    {
        var context = TestDbContextFactory.Create();
        var estado = new Estado { Nombre = "Nuevo" };
        var prioridad = new Prioridad { Nombre = "Alto", Descripcion = "d" };
        var entidad = new Entidad { Nombre = "Escuela" };
        var responsable = new Usuario
        {
            Nombre = "Ana", Apellido = "Responsable", Mail = "ana@resq.org",
            Contraseña = "hash", FechaDeIngreso = DateTime.Now, IdRol = 1
        };
        var otro = new Usuario
        {
            Nombre = "Beto", Apellido = "Otro", Mail = "beto@resq.org",
            Contraseña = "hash", FechaDeIngreso = DateTime.Now, IdRol = 1
        };
        context.AddRange(estado, prioridad, entidad, responsable, otro);
        await context.SaveChangesAsync();

        var caso = new Formulario
        {
            NombreSolicitante = "s", MailSolicitante = "s", TelefonoSolicitante = "s",
            Altura = "1", CodigoPostal = "1704",
            IdEstado = estado.Id, IdPrioridad = prioridad.Id, IdUsuarioResponsable = responsable.Id,
            EntidadId = entidad.Id
        };
        context.Formulario.Add(caso);
        await context.SaveChangesAsync();

        return (caso, responsable, otro, context);
    }

    private static HomeController CrearController(ResQDbContext context, Usuario usuario, string rol)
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
    public async Task Un_operador_no_ve_en_el_listado_los_casos_de_otro()
    {
        var (_, responsable, otro, context) = await Sembrar();
        var controller = CrearController(context, otro, RolesSistema.Operador);

        var resultado = await controller.Index(null, null, null, null);

        var view = Assert.IsType<ViewResult>(resultado);
        var vm = Assert.IsType<HomeIndexViewModel>(view.Model);
        Assert.All(vm.Columnas, c => Assert.Empty(c.Situaciones));
    }

    [Fact]
    public async Task Un_supervisor_ve_los_casos_de_todos()
    {
        var (_, _, otro, context) = await Sembrar();
        var controller = CrearController(context, otro, RolesSistema.Supervisor);

        var resultado = await controller.Index(null, null, null, null);

        var view = Assert.IsType<ViewResult>(resultado);
        var vm = Assert.IsType<HomeIndexViewModel>(view.Model);
        Assert.Contains(vm.Columnas, c => c.Situaciones.Count > 0);
    }

    /// <summary>La ruta por defecto es {controller}/{action}/{id?}: si el parametro
    /// no se llama "id", el codigo nunca llega y abrir un caso da siempre 404.</summary>
    [Fact]
    public void GetSituacionDetalle_recibe_el_codigo_en_el_parametro_id_de_la_ruta()
    {
        var parametro = Assert.Single(typeof(HomeController).GetMethod(nameof(HomeController.GetSituacionDetalle))!.GetParameters());
        Assert.Equal("id", parametro.Name);
        Assert.Equal(typeof(Guid), parametro.ParameterType);
    }

    /// <summary>SEC-02: un codigo que no existe no distingue "no es tuyo" de
    /// "no existe" (los dos dan 404).</summary>
    [Fact]
    public async Task Un_codigo_que_no_corresponde_a_ningun_caso_da_NotFound()
    {
        var (_, responsable, _, context) = await Sembrar();
        var controller = CrearController(context, responsable, RolesSistema.Administrador);

        var resultado = await controller.GetSituacionDetalle(Guid.NewGuid());

        Assert.IsType<NotFoundResult>(resultado);
    }

    [Fact]
    public async Task Un_operador_no_puede_ver_el_detalle_de_un_caso_ajeno()
    {
        var (caso, _, otro, context) = await Sembrar();
        var controller = CrearController(context, otro, RolesSistema.Operador);

        var resultado = await controller.GetSituacionDetalle(caso.Codigo);

        Assert.IsType<NotFoundResult>(resultado);
    }

    [Fact]
    public async Task El_responsable_si_puede_ver_el_detalle_de_su_caso()
    {
        var (caso, responsable, _, context) = await Sembrar();
        var controller = CrearController(context, responsable, RolesSistema.Operador);

        var resultado = await controller.GetSituacionDetalle(caso.Codigo);

        Assert.IsType<PartialViewResult>(resultado);
    }

    [Fact]
    public async Task Un_operador_no_puede_cambiar_el_estado_de_un_caso_ajeno()
    {
        var (caso, _, otro, context) = await Sembrar();
        var controller = CrearController(context, otro, RolesSistema.Operador);

        var resultado = await controller.CambiarEstado(new CambiarEstadoRequest { FormularioId = caso.Id, NuevoEstadoId = caso.IdEstado });

        Assert.IsType<NotFoundResult>(resultado);
    }

    [Fact]
    public async Task Un_operador_no_puede_asignar_responsable_en_un_caso_ajeno()
    {
        var (caso, _, otro, context) = await Sembrar();
        var controller = CrearController(context, otro, RolesSistema.Operador);

        var resultado = await controller.AsignarResponsable(new AsignarResponsableRequest { FormularioId = caso.Id, UsuarioId = otro.Id });

        Assert.IsType<NotFoundResult>(resultado);
    }

    [Fact]
    public async Task Un_operador_no_puede_comentar_en_un_caso_ajeno()
    {
        var (caso, _, otro, context) = await Sembrar();
        var controller = CrearController(context, otro, RolesSistema.Operador);

        var resultado = await controller.PublicarComentario(new ComentarioRequest { FormularioId = caso.Id, Texto = "hola" });

        var json = Assert.IsType<JsonResult>(resultado);
        Assert.False((bool)json.Value!.GetType().GetProperty("success")!.GetValue(json.Value)!);
    }

    [Fact]
    public async Task Un_operador_no_puede_editar_un_comentario_de_un_caso_ajeno()
    {
        var (caso, responsable, otro, context) = await Sembrar();
        var comentarioService = new ComentarioService(context, new EncryptionService(Clave));
        await comentarioService.PublicarAsync(caso.Id, responsable.Id, "texto original");
        var comentarioId = context.Comentario.Single().Id;

        var controller = CrearController(context, otro, RolesSistema.Operador);
        var resultado = await controller.EditarComentario(new ComentarioRequest { ComentarioId = comentarioId, Texto = "editado" });

        var json = Assert.IsType<JsonResult>(resultado);
        Assert.False((bool)json.Value!.GetType().GetProperty("success")!.GetValue(json.Value)!);
    }

    [Fact]
    public async Task Un_operador_no_puede_agendar_un_turno_en_un_caso_ajeno()
    {
        var (caso, _, otro, context) = await Sembrar();
        var controller = CrearController(context, otro, RolesSistema.Operador);

        var resultado = await controller.GuardarTurno(new TurnoDto
        {
            IdFormulario = caso.Id, Tipo = "Médico", Estado = "Pendiente", FechaHora = DateTime.Now.AddDays(1)
        });

        var json = Assert.IsType<JsonResult>(resultado);
        Assert.False((bool)json.Value!.GetType().GetProperty("success")!.GetValue(json.Value)!);
    }

    [Fact]
    public async Task Un_operador_no_puede_editar_un_turno_de_un_caso_ajeno()
    {
        var (caso, responsable, otro, context) = await Sembrar();
        var turnoService = new TurnoService(context, new EncryptionService(Clave));
        await turnoService.GuardarAsync(new TurnoDto
        {
            IdFormulario = caso.Id, Tipo = "Médico", Estado = "Pendiente", FechaHora = DateTime.Now.AddDays(1)
        }, responsable.Id);
        var turnoId = context.Turno.Single().Id;

        var controller = CrearController(context, otro, RolesSistema.Operador);
        // Intenta mentir el IdFormulario en el pedido: GuardarAsync lo ignora en
        // una edicion, asi que el chequeo debe validar contra el caso real.
        var resultado = await controller.GuardarTurno(new TurnoDto
        {
            Id = turnoId, IdFormulario = 999999, Tipo = "Médico", Estado = "Cumplido", FechaHora = DateTime.Now.AddDays(2)
        });

        var json = Assert.IsType<JsonResult>(resultado);
        Assert.False((bool)json.Value!.GetType().GetProperty("success")!.GetValue(json.Value)!);
    }

    [Fact]
    public async Task Un_operador_no_puede_eliminar_un_adjunto_de_un_caso_ajeno()
    {
        var (caso, _, otro, context) = await Sembrar();
        var raiz = Path.Combine(Path.GetTempPath(), "resq-sec01-" + Guid.NewGuid());
        var adjuntoService = new AdjuntoService(context, raiz, new EncryptionService(Clave));
        await adjuntoService.GuardarAsync(caso.Id, "informe.pdf", 4, new MemoryStream(new byte[] { 1, 2, 3, 4 }));
        var adjuntoId = context.Adjunto.Single().Id;

        var controller = CrearController(context, otro, RolesSistema.Operador);
        var resultado = await controller.EliminarAdjunto(adjuntoId);

        var json = Assert.IsType<JsonResult>(resultado);
        Assert.False((bool)json.Value!.GetType().GetProperty("success")!.GetValue(json.Value)!);
        Directory.Delete(raiz, recursive: true);
    }

    [Fact]
    public async Task Un_administrador_puede_operar_cualquier_caso()
    {
        var (caso, _, otro, context) = await Sembrar();
        var controller = CrearController(context, otro, RolesSistema.Administrador);

        var resultado = await controller.AsignarResponsable(new AsignarResponsableRequest { FormularioId = caso.Id, UsuarioId = otro.Id });

        var json = Assert.IsType<JsonResult>(resultado);
        Assert.True((bool)json.Value!.GetType().GetProperty("success")!.GetValue(json.Value)!);
    }
}
