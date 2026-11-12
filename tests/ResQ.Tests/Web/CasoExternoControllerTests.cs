using System.Net;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewFeatures;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using ResQ.Application.DTOs;
using ResQ.Application.Interfaces;
using ResQ.Application.Services;
using ResQ.Domain.Entities;
using ResQ.Web.Controllers;
using ResQ.Web.Models;

namespace ResQ.Tests.Web;

/// <summary>FORM-EXT: pagina publica de envio de casos.</summary>
public class CasoExternoControllerTests
{
    private sealed class ServicioFalso : IFormularioExternoService
    {
        public List<FormularioExternoDto> Enviados { get; } = new();

        public Task<ResultadoOperacionDto> EnviarAsync(FormularioExternoDto dto)
        {
            Enviados.Add(dto);
            return Task.FromResult(ResultadoOperacionDto.Ok());
        }

        public Task<List<FormularioExternoDto>> GetPendientesAsync() => throw new NotImplementedException();
        public Task<int> ContarPendientesAsync() => throw new NotImplementedException();
        public Task<ResultadoOperacionDto> AceptarAsync(int id, int usuarioId, int prioridadId, int responsableId) => throw new NotImplementedException();
        public Task<ResultadoOperacionDto> ImportarAsync(List<FormularioExternoDto> casos, int usuarioId) => throw new NotImplementedException();
        public Task<ResultadoOperacionDto> RechazarAsync(int id, int usuarioId, string motivo) => throw new NotImplementedException();
    }

    private static (CasoExternoController Controller, ServicioFalso Servicio) Armar()
    {
        var context = TestDbContextFactory.Create();
        context.Entidad.Add(new Entidad { Nombre = "Escuela Primaria N° 5" });
        context.SaveChanges();

        var servicio = new ServicioFalso();
        var httpContext = new DefaultHttpContext();
        httpContext.Connection.RemoteIpAddress = IPAddress.Parse("203.0.113.9");

        var controllerContext = new ControllerContext { HttpContext = httpContext };
        // Sin formulario en el request, la validacion del captcha falla antes de llamar a
        // Cloudflare y deja pasar el pedido (mismo camino que si Cloudflare no responde).
        var http = new ServiceCollection().AddHttpClient()
            .BuildServiceProvider().GetRequiredService<IHttpClientFactory>();
        var controller = new CasoExternoController(servicio, new CatalogoService(context), new MemoryCache(new MemoryCacheOptions()),
            http, new Microsoft.Extensions.Configuration.ConfigurationBuilder().Build(),
            Microsoft.Extensions.Logging.Abstractions.NullLogger<CasoExternoController>.Instance)
        {
            ControllerContext = controllerContext,
            TempData = new TempDataDictionary(httpContext, new NoopTempDataProvider()),
            Url = new FakeUrlHelper(controllerContext)
        };
        return (controller, servicio);
    }

    private static CasoExternoViewModel Pedido(string mail = "a@b.com") => new()
    {
        NombreSolicitante = "Alberto Martinez", MailSolicitante = mail, TelefonoSolicitante = "1130221838",
        NombreMenor = "Mario Gutierrez", DNI = "80569754", FechaNacimiento = DateTime.Today.AddYears(-6),
        Calle = "Dr Angel Gallardo", Altura = "842", CodigoPostal = "1663", EntidadId = 1,
        RequiereMesaArticulacion = true, CriteriosSeleccionados = new() { 1, 2 }
    };

    [Fact]
    public async Task Un_pedido_valido_se_envia_y_redirige_a_recibido()
    {
        var (controller, servicio) = Armar();

        var resultado = await controller.Nuevo(Pedido());

        Assert.Equal(nameof(CasoExternoController.Recibido), Assert.IsType<RedirectToActionResult>(resultado).ActionName);
        var enviado = Assert.Single(servicio.Enviados);
        Assert.Equal(6, enviado.Edad);   // se calcula en el servidor
        Assert.True(enviado.MesaArticulacion);
        Assert.Equal(new[] { 1, 2 }, enviado.Criterios);
    }

    [Fact]
    public async Task Con_el_honeypot_completo_responde_recibido_pero_no_guarda()
    {
        var (controller, servicio) = Armar();
        var pedido = Pedido();
        pedido.Sitio = "http://spam.example";

        var resultado = await controller.Nuevo(pedido);

        Assert.IsType<RedirectToActionResult>(resultado);
        Assert.Empty(servicio.Enviados);
    }

    [Fact]
    public async Task El_cuarto_envio_de_la_misma_ip_responde_recibido_pero_no_guarda()
    {
        var (controller, servicio) = Armar();

        for (var i = 0; i < CasoExternoController.MaxEnviosPorHora + 1; i++)
            Assert.IsType<RedirectToActionResult>(await controller.Nuevo(Pedido($"persona{i}@b.com")));

        Assert.Equal(CasoExternoController.MaxEnviosPorHora, servicio.Enviados.Count);
    }

    [Fact]
    public async Task El_limite_tambien_corre_por_mail_aunque_cambie_la_ip()
    {
        var (controller, servicio) = Armar();

        for (var i = 0; i < CasoExternoController.MaxEnviosPorHora + 1; i++)
        {
            controller.HttpContext.Connection.RemoteIpAddress = IPAddress.Parse($"198.51.100.{i + 1}");
            await controller.Nuevo(Pedido("siempre@el.mismo"));
        }

        Assert.Equal(CasoExternoController.MaxEnviosPorHora, servicio.Enviados.Count);
    }

    [Fact]
    public async Task Un_pedido_invalido_vuelve_a_la_vista_y_no_cuenta_para_el_limite()
    {
        var (controller, servicio) = Armar();
        controller.ModelState.AddModelError(nameof(CasoExternoViewModel.DNI), "El DNI es obligatorio");

        for (var i = 0; i < CasoExternoController.MaxEnviosPorHora + 2; i++)
            Assert.IsType<ViewResult>(await controller.Nuevo(Pedido()));

        Assert.Empty(servicio.Enviados);

        controller.ModelState.Clear();
        await controller.Nuevo(Pedido());
        Assert.Single(servicio.Enviados);
    }

    [Fact]
    public void La_pagina_es_publica_y_el_envio_exige_token_antiforgery()
    {
        var tipo = typeof(CasoExternoController);

        Assert.NotEmpty(tipo.GetCustomAttributes(typeof(AllowAnonymousAttribute), inherit: true));
        Assert.Empty(tipo.GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true));

        var post = tipo.GetMethods()
            .Single(m => m.Name == nameof(CasoExternoController.Nuevo) && m.GetParameters().Length == 1);
        Assert.NotEmpty(post.GetCustomAttributes(typeof(ValidateAntiForgeryTokenAttribute), inherit: true));
    }
}
