using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using ResQ.Application.DTOs;
using ResQ.Application.Interfaces;
using ResQ.Web.Controllers;

namespace ResQ.Tests.Web;

/// <summary>FORM-EXT: bandeja de casos externos para supervision y administracion.</summary>
public class CasosExternosControllerTests
{
    private sealed class ServicioFalso : IFormularioExternoService
    {
        public ResultadoOperacionDto ResultadoAceptar { get; set; } = new() { Exito = true, IdFormulario = 7 };
        public (int Id, int Usuario, string Motivo)? Rechazo { get; private set; }

        public Task<ResultadoOperacionDto> EnviarAsync(FormularioExternoDto dto) => throw new NotImplementedException();
        public Task<List<FormularioExternoDto>> GetPendientesAsync() => Task.FromResult(new List<FormularioExternoDto>());
        public Task<ResultadoOperacionDto> AceptarAsync(int id, int usuarioId) => Task.FromResult(ResultadoAceptar);

        public Task<ResultadoOperacionDto> RechazarAsync(int id, int usuarioId, string motivo)
        {
            Rechazo = (id, usuarioId, motivo);
            return Task.FromResult(string.IsNullOrWhiteSpace(motivo)
                ? ResultadoOperacionDto.Error("Indicá el motivo del rechazo.")
                : ResultadoOperacionDto.Ok());
        }
    }

    private static CasosExternosController Armar(ServicioFalso servicio)
    {
        var httpContext = new DefaultHttpContext
        {
            User = new ClaimsPrincipal(new ClaimsIdentity(
                new[] { new Claim(ClaimTypes.NameIdentifier, "42") }, "TestAuth"))
        };
        var controllerContext = new ControllerContext { HttpContext = httpContext };
        return new CasosExternosController(servicio)
        {
            ControllerContext = controllerContext,
            TempData = new TempDataDictionary(httpContext, new NoopTempDataProvider()),
            Url = new FakeUrlHelper(controllerContext)
        };
    }

    [Fact]
    public void Solo_administracion_y_supervision_entran_a_la_bandeja()
    {
        var autorizacion = Assert.Single(
            typeof(CasosExternosController).GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true))
            as AuthorizeAttribute;

        var roles = autorizacion!.Roles!.Split(',');
        Assert.Equal(new[] { "Administrador", "Supervisor" }.Order(), roles.Order());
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
    public async Task Aceptar_avisa_el_numero_del_caso_creado()
    {
        var controller = Armar(new ServicioFalso());

        var resultado = await controller.Aceptar(5);

        Assert.Equal(nameof(CasosExternosController.Index), Assert.IsType<RedirectToActionResult>(resultado).ActionName);
        Assert.Contains("#SIT-007", (string)controller.TempData["SuccessMessage"]!);
    }

    [Fact]
    public async Task Aceptar_un_caso_ya_revisado_muestra_el_error()
    {
        var servicio = new ServicioFalso { ResultadoAceptar = ResultadoOperacionDto.Error("Este caso ya fue revisado.") };
        var controller = Armar(servicio);

        await controller.Aceptar(5);

        Assert.Equal("Este caso ya fue revisado.", controller.TempData["ErrorMessage"]);
        Assert.Null(controller.TempData["SuccessMessage"]);
    }

    [Fact]
    public async Task Rechazar_manda_el_usuario_actual_y_el_motivo()
    {
        var servicio = new ServicioFalso();
        var controller = Armar(servicio);

        await controller.Rechazar(5, "Falta información");

        Assert.Equal((5, 42, "Falta información"), servicio.Rechazo);
        Assert.NotNull(controller.TempData["SuccessMessage"]);
    }

    [Fact]
    public async Task Rechazar_sin_motivo_muestra_el_error()
    {
        var controller = Armar(new ServicioFalso());

        await controller.Rechazar(5, null);

        Assert.Equal("Indicá el motivo del rechazo.", controller.TempData["ErrorMessage"]);
    }
}
