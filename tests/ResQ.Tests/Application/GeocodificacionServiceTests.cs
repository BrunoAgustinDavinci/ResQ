using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using ResQ.Application.Services;

namespace ResQ.Tests.Application;

/// <summary>MAPA-01: GeocodificacionService.GeocodificarAsync contra un HttpClient
/// con handler falso, sin pegarle a Nominatim de verdad.</summary>
public class GeocodificacionServiceTests
{
    private sealed class HandlerFalso : HttpMessageHandler
    {
        private readonly HttpStatusCode _status;
        private readonly string _cuerpo;
        public HandlerFalso(HttpStatusCode status, string cuerpo) { _status = status; _cuerpo = cuerpo; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken) =>
            Task.FromResult(new HttpResponseMessage(_status) { Content = new StringContent(_cuerpo) });
    }

    private static GeocodificacionService CrearSut(HttpStatusCode status, string cuerpo)
    {
        var http = new HttpClient(new HandlerFalso(status, cuerpo)) { BaseAddress = new Uri("https://nominatim.example/") };
        return new GeocodificacionService(http, NullLogger<GeocodificacionService>.Instance);
    }

    [Fact]
    public async Task Devuelve_las_coordenadas_del_primer_resultado()
    {
        var sut = CrearSut(HttpStatusCode.OK, """[{"lat":"-34.5","lon":"-58.7"}]""");

        var resultado = await sut.GeocodificarAsync("Av. Siempre Viva 742, San Miguel");

        Assert.Equal(-34.5, resultado!.Value.Lat);
        Assert.Equal(-58.7, resultado.Value.Lng);
    }

    [Fact]
    public async Task Devuelve_null_si_no_hay_resultados()
    {
        var sut = CrearSut(HttpStatusCode.OK, "[]");

        Assert.Null(await sut.GeocodificarAsync("direccion inexistente"));
    }

    [Fact]
    public async Task Devuelve_null_si_el_servicio_responde_error()
    {
        var sut = CrearSut(HttpStatusCode.InternalServerError, "");

        Assert.Null(await sut.GeocodificarAsync("cualquier direccion"));
    }

    [Fact]
    public async Task Devuelve_null_para_una_direccion_vacia_sin_pegarle_al_servicio()
    {
        var sut = CrearSut(HttpStatusCode.OK, """[{"lat":"-34.5","lon":"-58.7"}]""");

        Assert.Null(await sut.GeocodificarAsync(""));
    }
}
