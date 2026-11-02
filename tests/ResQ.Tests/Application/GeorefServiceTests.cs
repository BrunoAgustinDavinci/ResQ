using System.Net;
using Microsoft.Extensions.Logging.Abstractions;
using ResQ.Application.Services;

namespace ResQ.Tests.Application;

/// <summary>DIR-01: buscador de calles y direcciones sobre la API Georef (respuestas con la forma real).</summary>
public class GeorefServiceTests
{
    private sealed class HandlerFalso : HttpMessageHandler
    {
        private readonly HttpStatusCode _status;
        private readonly string _cuerpo;
        public string? UltimaUrl { get; private set; }
        public HandlerFalso(HttpStatusCode status, string cuerpo) { _status = status; _cuerpo = cuerpo; }

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            UltimaUrl = request.RequestUri!.AbsoluteUri;   // ToString() des-escapa los %XX
            return Task.FromResult(new HttpResponseMessage(_status) { Content = new StringContent(_cuerpo) });
        }
    }

    private static (GeorefService Sut, HandlerFalso Handler) Armar(string cuerpo, HttpStatusCode status = HttpStatusCode.OK)
    {
        var handler = new HandlerFalso(status, cuerpo);
        var http = new HttpClient(handler) { BaseAddress = new Uri("https://georef.example/api/") };
        return (new GeorefService(http, NullLogger<GeorefService>.Instance), handler);
    }

    private static string Calle(string nombre, string deptoId, string depto, string localidad, int? inicio = 1, int? fin = 1000) =>
        "{\"altura\":{\"fin\":{\"derecha\":" + fin + ",\"izquierda\":" + fin + "},\"inicio\":{\"derecha\":" + inicio + ",\"izquierda\":" + inicio + "}}," +
        "\"categoria\":\"CALLE\",\"departamento\":{\"id\":\"" + deptoId + "\",\"nombre\":\"" + depto + "\"},\"id\":\"x\"," +
        "\"localidad_censal\":{\"id\":\"y\",\"nombre\":\"" + localidad + "\"},\"nombre\":\"" + nombre + "\"}";

    private static string Calles(params string[] calles) =>
        "{\"calles\":[" + string.Join(",", calles) + "],\"cantidad\":" + calles.Length + "}";

    [Fact]
    public async Task Las_calles_de_San_Miguel_van_primero_y_el_resto_ordenado()
    {
        var (sut, _) = Armar(Calles(
            Calle("MARMOL", "06427", "La Matanza", "La Matanza"),
            Calle("DEL MARMOL", "06448", "Lobos", "Lobos"),
            Calle("MARMOL", "06760", "San Miguel", "Bella Vista"),
            Calle("MARMOL", "06434", "Almirante Brown", "Almirante Brown")));

        var resultado = await sut.BuscarCallesAsync("marmol");

        Assert.Equal("06760", resultado[0].DepartamentoId);                                   // San Miguel primero
        Assert.Equal(new[] { "Del Marmol", "Marmol", "Marmol" }, resultado.Skip(1).Select(c => c.Nombre));
        Assert.Equal("Bella Vista, San Miguel", resultado[0].Zona);
    }

    [Fact]
    public async Task Convierte_las_mayusculas_de_Georef_a_texto_legible()
    {
        var (sut, _) = Armar(Calles(Calle("25 DE MAYO", "06760", "San Miguel", "San Miguel")));

        var calle = Assert.Single(await sut.BuscarCallesAsync("mayo"));

        Assert.Equal("25 de Mayo", calle.Nombre);
        Assert.Equal("San Miguel", calle.Zona);   // localidad igual al partido: no se repite
    }

    [Fact]
    public async Task Los_nombres_de_partido_se_dejan_como_los_escribe_Georef()
    {
        var (sut, _) = Armar(Calles(Calle("MITRE", "06357", "General Las Heras", "General Las Heras")));

        Assert.Equal("General Las Heras", Assert.Single(await sut.BuscarCallesAsync("mitre")).Zona);   // "Las" no es una particula aca
    }

    [Theory]
    [InlineData("3158 MARMOL", "Marmol")]
    [InlineData("4234 DR ANGEL GALLARDO", "Dr Angel Gallardo")]
    [InlineData("33 MARMOL", "Marmol")]
    [InlineData("30 AV MITRE", "Av Mitre")]
    [InlineData("25 DE MAYO", "25 de Mayo")]
    [InlineData("9 DE JULIO", "9 de Julio")]
    [InlineData("12 DEL LIBERTADOR", "12 del Libertador")]
    [InlineData("MARMOL", "Marmol")]
    public async Task Saca_el_codigo_numerico_que_la_cartografia_le_pone_a_algunas_calles(string crudo, string esperado)
    {
        var (sut, _) = Armar(Calles(Calle(crudo, "06760", "San Miguel", "San Miguel")));

        Assert.Equal(esperado, Assert.Single(await sut.BuscarCallesAsync("calle")).Nombre);
    }

    [Fact]
    public async Task Dos_calles_que_quedan_iguales_sin_el_codigo_se_muestran_una_sola_vez()
    {
        var (sut, _) = Armar(Calles(
            Calle("3158 MARMOL", "06760", "San Miguel", "San Miguel"),
            Calle("MARMOL", "06760", "San Miguel", "San Miguel")));

        Assert.Single(await sut.BuscarCallesAsync("marmol"));
    }

    [Fact]
    public async Task Informa_el_rango_de_numeros_de_la_calle()
    {
        var (sut, _) = Armar(Calles(Calle("MARMOL", "06760", "San Miguel", "San Miguel", inicio: 201, fin: 1600)));

        var calle = Assert.Single(await sut.BuscarCallesAsync("marmol"));

        Assert.Equal(201, calle.AlturaMinima);
        Assert.Equal(1600, calle.AlturaMaxima);
    }

    [Fact]
    public async Task No_repite_la_misma_calle_en_la_misma_zona_y_corta_en_quince()
    {
        var repetidas = Calles(Calle("MITRE", "06760", "San Miguel", "San Miguel"), Calle("MITRE", "06760", "San Miguel", "San Miguel"));
        Assert.Single(await Armar(repetidas).Sut.BuscarCallesAsync("mitre"));

        var muchas = Calles(Enumerable.Range(1, 40).Select(i => Calle("MITRE", $"06{i:D3}", $"Partido {i}", $"Partido {i}")).ToArray());
        Assert.Equal(15, (await Armar(muchas).Sut.BuscarCallesAsync("mitre")).Count);
    }

    [Theory]
    [InlineData("")]
    [InlineData("ma")]
    [InlineData("  a ")]
    public async Task Con_menos_de_tres_letras_no_pregunta_nada(string texto)
    {
        var (sut, handler) = Armar(Calles(Calle("MARMOL", "06760", "San Miguel", "San Miguel")));

        Assert.Empty(await sut.BuscarCallesAsync(texto));
        Assert.Null(handler.UltimaUrl);
    }

    [Fact]
    public async Task Busca_en_la_provincia_de_Buenos_Aires_con_el_texto_escapado()
    {
        var (sut, handler) = Armar(Calles());

        await sut.BuscarCallesAsync("san martín");

        Assert.Contains("provincia=06", handler.UltimaUrl);
        Assert.Contains("nombre=san%20mart%C3%ADn", handler.UltimaUrl);
    }

    [Fact]
    public async Task Si_el_servicio_falla_las_sugerencias_quedan_vacias_sin_romper_nada()
    {
        Assert.Empty(await Armar("", HttpStatusCode.InternalServerError).Sut.BuscarCallesAsync("marmol"));
        Assert.Empty(await Armar("esto no es json").Sut.BuscarCallesAsync("marmol"));
    }

    // ------------------------------------------------------------ ubicar
    private const string RespuestaDireccion = """
        {"direcciones":[{"altura":{"valor":4072},"calle":{"nombre":"MARMOL"},"departamento":{"id":"06427","nombre":"La Matanza"},
         "nomenclatura":"MARMOL 4072, La Matanza, Buenos Aires","ubicacion":{"lat":-34.685264538528685,"lon":-58.57738013917476}}],"total":1}
        """;

    [Fact]
    public async Task Ubica_la_calle_y_el_numero_dentro_del_partido_elegido()
    {
        var (sut, handler) = Armar(RespuestaDireccion);

        var punto = await sut.UbicarAsync("Marmol", "4072", "06427");

        Assert.Equal(-34.685264538528685, punto!.Lat);
        Assert.Equal(-58.57738013917476, punto.Lng);
        Assert.Equal("Marmol 4072, La Matanza, Buenos Aires", punto.Direccion);
        Assert.Contains("departamento=06427", handler.UltimaUrl);
        Assert.Contains("direccion=Marmol%204072", handler.UltimaUrl);
    }

    [Fact]
    public async Task Si_el_numero_no_existe_en_esa_calle_no_inventa_un_punto()
    {
        var (sut, _) = Armar("""{"direcciones":[],"total":0}""");

        Assert.Null(await sut.UbicarAsync("Marmol", "4072", "06760"));
    }

    [Theory]
    [InlineData("", "10", "06760")]
    [InlineData("Marmol", "", "06760")]
    [InlineData("Marmol", "10", "")]
    public async Task Sin_calle_numero_o_partido_no_pregunta(string calle, string altura, string depto)
    {
        var (sut, handler) = Armar(RespuestaDireccion);

        Assert.Null(await sut.UbicarAsync(calle, altura, depto));
        Assert.Null(handler.UltimaUrl);
    }

    [Fact]
    public async Task Si_la_ubicacion_viene_vacia_o_el_servicio_falla_devuelve_null()
    {
        var sinUbicacion = """{"direcciones":[{"nomenclatura":"X","ubicacion":{"lat":null,"lon":null}}]}""";
        Assert.Null(await Armar(sinUbicacion).Sut.UbicarAsync("Marmol", "1", "06760"));
        Assert.Null(await Armar("", HttpStatusCode.ServiceUnavailable).Sut.UbicarAsync("Marmol", "1", "06760"));
    }
}
