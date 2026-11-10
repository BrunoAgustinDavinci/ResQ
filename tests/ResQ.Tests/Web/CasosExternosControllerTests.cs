using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using ResQ.Application.DTOs;
using ResQ.Application.Interfaces;
using ResQ.Application.Services;
using ResQ.Domain.Entities;
using ResQ.Web.Controllers;
using ResQ.Web.Models;

namespace ResQ.Tests.Web;

/// <summary>Bandeja de situaciones: revision de a un caso para supervision y administracion.</summary>
public class CasosExternosControllerTests
{
    private sealed class ServicioFalso : IFormularioExternoService
    {
        public List<FormularioExternoDto> Pendientes { get; set; } = new();
        public ResultadoOperacionDto ResultadoAceptar { get; set; } = new() { Exito = true, IdFormulario = 7 };
        public (int Id, int Usuario, int Prioridad, int Responsable)? Aceptado { get; private set; }
        public (int Id, int Usuario, string Motivo)? Rechazo { get; private set; }

        public Task<ResultadoOperacionDto> EnviarAsync(FormularioExternoDto dto) => throw new NotImplementedException();
        public Task<ResultadoOperacionDto> ImportarAsync(List<FormularioExternoDto> casos, int usuarioId) => throw new NotImplementedException();
        public Task<List<FormularioExternoDto>> GetPendientesAsync() => Task.FromResult(Pendientes);
        public Task<int> ContarPendientesAsync() => Task.FromResult(Pendientes.Count);

        public Task<ResultadoOperacionDto> AceptarAsync(int id, int usuarioId, int prioridadId, int responsableId)
        {
            Aceptado = (id, usuarioId, prioridadId, responsableId);
            return Task.FromResult(ResultadoAceptar);
        }

        public Task<ResultadoOperacionDto> RechazarAsync(int id, int usuarioId, string motivo)
        {
            Rechazo = (id, usuarioId, motivo);
            return Task.FromResult(string.IsNullOrWhiteSpace(motivo)
                ? ResultadoOperacionDto.Error("Indicá el motivo de la devolución.")
                : ResultadoOperacionDto.Ok());
        }
    }

    private static CasosExternosController Armar(ServicioFalso servicio)
    {
        var context = TestDbContextFactory.Create();
        context.Prioridad.Add(new Prioridad { Nombre = "Alta", Descripcion = "a", Orden = 1 });
        context.Usuario.Add(new Usuario { Nombre = "Ana", Apellido = "L", Mail = "a@b.com", Contraseña = "x", IdRol = 1 });
        context.SaveChanges();

        var httpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(
                new[] { new Claim(ClaimTypes.NameIdentifier, "42") }, "TestAuth"))
        };
        var controllerContext = new ControllerContext { HttpContext = httpContext };
        return new CasosExternosController(servicio, new CatalogoService(context))
        {
            ControllerContext = controllerContext,
            TempData = new TempDataDictionary(httpContext, new NoopTempDataProvider()),
            Url = new FakeUrlHelper(controllerContext)
        };
    }

    private static List<FormularioExternoDto> Pendientes(int cantidad) =>
        Enumerable.Range(1, cantidad).Select(i => new FormularioExternoDto { Id = i * 10, NombreMenor = $"Menor {i}" }).ToList();

    [Fact]
    public void Solo_administracion_y_supervision_entran_a_la_bandeja()
    {
        var autorizacion = Assert.Single(
            typeof(CasosExternosController).GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true))
            as AuthorizeAttribute;

        var roles = autorizacion!.Roles!.Split(',');
        Assert.Equal(new[] { "Supervisor" }, roles);
        Assert.DoesNotContain("Operador", roles);
    }

    [Theory]
    [InlineData(nameof(CasosExternosController.Aceptar))]
    [InlineData(nameof(CasosExternosController.Rechazar))]
    public void Las_acciones_que_cambian_datos_exigen_token_antiforgery(string accion)
    {
        var metodo = typeof(CasosExternosController).GetMethod(accion)!;
        Assert.NotEmpty(metodo.GetCustomAttributes(typeof(ValidateAntiForgeryTokenAttribute), inherit: true));
        Assert.NotEmpty(metodo.GetCustomAttributes(typeof(HttpPostAttribute), inherit: true));
    }

    [Fact]
    public async Task Sin_pendientes_la_bandeja_queda_vacia()
    {
        var controller = Armar(new ServicioFalso());

        var vm = Assert.IsType<RevisionCasoViewModel>(Assert.IsType<ViewResult>(await controller.Index()).Model);

        Assert.Null(vm.Caso);
        Assert.Equal(0, vm.Total);
    }

    [Fact]
    public async Task Muestra_el_caso_de_la_posicion_pedida_y_la_acota_al_rango()
    {
        var controller = Armar(new ServicioFalso { Pendientes = Pendientes(3) });

        var segundo = (RevisionCasoViewModel)((ViewResult)await controller.Index(n: 2)).Model!;
        var pasado = (RevisionCasoViewModel)((ViewResult)await controller.Index(n: 99)).Model!;
        var negativo = (RevisionCasoViewModel)((ViewResult)await controller.Index(n: -4)).Model!;

        Assert.Equal("Menor 2", segundo.Caso!.NombreMenor);
        Assert.Equal((2, 3), (segundo.Posicion, segundo.Total));
        Assert.Equal("Menor 3", pasado.Caso!.NombreMenor);
        Assert.Equal("Menor 1", negativo.Caso!.NombreMenor);
    }

    [Fact]
    public async Task Cada_caso_arranca_con_la_eleccion_del_anterior_y_con_el_usuario_como_responsable()
    {
        var controller = Armar(new ServicioFalso { Pendientes = Pendientes(2) });

        var primero = (RevisionCasoViewModel)((ViewResult)await controller.Index()).Model!;
        var siguiente = (RevisionCasoViewModel)((ViewResult)await controller.Index(2, prioridadId: 5, responsableId: 9)).Model!;

        Assert.Null(primero.PrioridadId);          // la primera vez no hay prioridad elegida
        Assert.Equal(42, primero.ResponsableId);   // por defecto, quien revisa
        Assert.Equal(5, siguiente.PrioridadId);
        Assert.Equal(9, siguiente.ResponsableId);
        Assert.NotEmpty(siguiente.Prioridades);
        Assert.NotEmpty(siguiente.Responsables);
    }

    [Fact]
    public async Task Aceptar_manda_la_prioridad_y_el_responsable_y_vuelve_al_mismo_lugar_de_la_fila()
    {
        var servicio = new ServicioFalso();
        var controller = Armar(servicio);

        var resultado = await controller.Aceptar(id: 20, prioridadId: 3, responsableId: 9, n: 2);

        Assert.Equal((20, 42, 3, 9), servicio.Aceptado);
        var redirect = Assert.IsType<RedirectToActionResult>(resultado);
        Assert.Equal(nameof(CasosExternosController.Index), redirect.ActionName);
        Assert.Equal(2, redirect.RouteValues!["n"]);
        Assert.Equal(3, redirect.RouteValues["prioridadId"]);
        Assert.Equal(9, redirect.RouteValues["responsableId"]);
        Assert.Contains("#SIT-007", (string)controller.TempData["SuccessMessage"]!);
    }

    [Fact]
    public async Task Aceptar_un_caso_ya_revisado_muestra_el_error()
    {
        var servicio = new ServicioFalso { ResultadoAceptar = ResultadoOperacionDto.Error("Este caso ya fue revisado.") };
        var controller = Armar(servicio);

        await controller.Aceptar(5, 3, 9, 1);

        Assert.Equal("Este caso ya fue revisado.", controller.TempData["ErrorMessage"]);
        Assert.Null(controller.TempData["SuccessMessage"]);
    }

    [Fact]
    public async Task Devolver_manda_el_usuario_actual_y_el_motivo_y_conserva_las_elecciones()
    {
        var servicio = new ServicioFalso();
        var controller = Armar(servicio);

        var resultado = await controller.Rechazar(id: 5, motivo: "Falta información", prioridadId: 3, responsableId: 9, n: 4);

        Assert.Equal((5, 42, "Falta información"), servicio.Rechazo);
        var redirect = Assert.IsType<RedirectToActionResult>(resultado);
        Assert.Equal(4, redirect.RouteValues!["n"]);
        Assert.Equal(3, redirect.RouteValues["prioridadId"]);
        Assert.NotNull(controller.TempData["SuccessMessage"]);
    }

    [Fact]
    public async Task Devolver_sin_motivo_muestra_el_error_y_sin_eleccion_previa_no_inventa_una()
    {
        var controller = Armar(new ServicioFalso());

        var resultado = await controller.Rechazar(5, null);

        Assert.Equal("Indicá el motivo de la devolución.", controller.TempData["ErrorMessage"]);
        Assert.Null(Assert.IsType<RedirectToActionResult>(resultado).RouteValues!["prioridadId"]);
    }
}
