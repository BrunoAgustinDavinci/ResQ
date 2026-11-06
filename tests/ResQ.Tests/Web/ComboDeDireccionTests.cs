using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ResQ.Application.DTOs;
using ResQ.Application.Interfaces;
using ResQ.Application.Services;
using ResQ.Domain.Common;
using ResQ.Web.Controllers;

namespace ResQ.Tests.Web;

/// <summary>DIR-01: combo de calle, ubicacion en el partido elegido y guardado de lo elegido.</summary>
public class ComboDeDireccionTests
{
    private const string Clave = "clave-de-prueba-para-los-tests-32b";

    private sealed class GeorefFalso : IGeorefService
    {
        public List<CalleSugeridaDto> Calles { get; set; } = new();
        public UbicacionDto? Exacta { get; set; }
        public (string Calle, string Altura, string Depto)? Pedida { get; private set; }

        public Task<List<CalleSugeridaDto>> BuscarCallesAsync(string texto) => Task.FromResult(Calles);

        public Task<UbicacionDto?> UbicarAsync(string calle, string altura, string departamentoId)
        {
            Pedida = (calle, altura, departamentoId);
            return Task.FromResult(Exacta);
        }
    }

    /// <summary>Registra cada texto que le llega y responde con un punto fijo (o null).</summary>
    private sealed class GeocodificadorRegistrador : IGeocodificacionService
    {
        public List<string> Pedidos { get; } = new();
        public (double Lat, double Lng)? Respuesta { get; set; }

        public Task<(double Lat, double Lng)?> GeocodificarAsync(string direccion)
        {
            Pedidos.Add(direccion);
            return Task.FromResult(Respuesta);
        }
    }

    private static T Propiedad<T>(object json, string nombre) =>
        (T)json.GetType().GetProperty(nombre)!.GetValue(json)!;

    // --------------------------------------------------------------- endpoints
    [Fact]
    public async Task Las_sugerencias_marcan_las_calles_de_San_Miguel()
    {
        var georef = new GeorefFalso
        {
            Calles = new()
            {
                new() { Nombre = "Marmol", DepartamentoId = "06760", Departamento = "San Miguel", Localidad = "Bella Vista", AlturaMinima = 201, AlturaMaxima = 1600 },
                new() { Nombre = "Marmol", DepartamentoId = "06427", Departamento = "La Matanza", Localidad = "La Matanza" }
            }
        };

        var json = Assert.IsType<JsonResult>(await new GeocodificacionController(new GeocodificadorRegistrador(), georef).Calles("marmol")).Value!;

        var filas = ((System.Collections.IEnumerable)json).Cast<object>().ToList();
        Assert.Equal(2, filas.Count);
        Assert.True(Propiedad<bool>(filas[0], "delPartido"));
        Assert.Equal("Bella Vista, San Miguel", Propiedad<string>(filas[0], "zona"));
        Assert.False(Propiedad<bool>(filas[1], "delPartido"));
        Assert.Equal("06427", Propiedad<string>(filas[1], "departamentoId"));
    }

    [Fact]
    public async Task Ubicar_usa_primero_la_cartografia_oficial_del_partido_elegido()
    {
        var georef = new GeorefFalso { Exacta = new() { Lat = -34.68, Lng = -58.57, Direccion = "Marmol 4072, La Matanza, Buenos Aires" } };
        var nominatim = new GeocodificadorRegistrador { Respuesta = (1, 1) };

        var json = Assert.IsType<JsonResult>(await new GeocodificacionController(nominatim, georef)
            .Ubicar("Marmol", "4072", "06427", "La Matanza")).Value!;

        Assert.True(Propiedad<bool>(json, "ok"));
        Assert.False(Propiedad<bool>(json, "aproximada"));
        Assert.Equal(-34.68, Propiedad<double>(json, "lat"));
        Assert.Equal("Marmol 4072, La Matanza, Buenos Aires", Propiedad<string>(json, "direccion"));
        Assert.Equal(("Marmol", "4072", "06427"), georef.Pedida);
        Assert.Empty(nominatim.Pedidos);   // no hizo falta la busqueda de texto
    }

    [Fact]
    public async Task Si_la_cartografia_no_la_tiene_busca_por_texto_en_el_mismo_partido_y_lo_marca_aproximado()
    {
        var nominatim = new GeocodificadorRegistrador { Respuesta = (-34.5, -58.7) };

        var json = Assert.IsType<JsonResult>(await new GeocodificacionController(nominatim, new GeorefFalso())
            .Ubicar("Marmol", "4072", "06427", "La Matanza")).Value!;

        Assert.True(Propiedad<bool>(json, "ok"));
        Assert.True(Propiedad<bool>(json, "aproximada"));
        Assert.Equal("Marmol 4072, La Matanza", Propiedad<string>(json, "direccion"));
        Assert.Equal("Marmol 4072, La Matanza, Buenos Aires, Argentina", Assert.Single(nominatim.Pedidos));
    }

    [Fact]
    public async Task Sin_partido_elegido_se_asume_San_Miguel_como_siempre()
    {
        var nominatim = new GeocodificadorRegistrador { Respuesta = (-34.5, -58.7) };

        await new GeocodificacionController(nominatim, new GeorefFalso()).Ubicar("Marmol", "4072", null, null);

        Assert.Equal("Marmol 4072, San Miguel, Buenos Aires, Argentina", Assert.Single(nominatim.Pedidos));
    }

    [Theory]
    [InlineData(null, "10")]
    [InlineData("Marmol", null)]
    [InlineData("  ", "10")]
    public async Task Sin_calle_o_numero_no_hay_ubicacion_y_no_se_pregunta_a_nadie(string? calle, string? altura)
    {
        var nominatim = new GeocodificadorRegistrador { Respuesta = (1, 1) };
        var georef = new GeorefFalso { Exacta = new() { Lat = 1, Lng = 1 } };

        var json = Assert.IsType<JsonResult>(await new GeocodificacionController(nominatim, georef).Ubicar(calle, altura, "06760", "San Miguel")).Value!;

        Assert.False(Propiedad<bool>(json, "ok"));
        Assert.Null(georef.Pedida);
        Assert.Empty(nominatim.Pedidos);
    }

    [Fact]
    public async Task Si_no_encuentra_la_direccion_no_inventa_un_punto()
    {
        var json = Assert.IsType<JsonResult>(await new GeocodificacionController(new GeocodificadorRegistrador(), new GeorefFalso())
            .Ubicar("Inexistente", "1", "06760", "San Miguel")).Value!;

        Assert.False(Propiedad<bool>(json, "ok"));
    }

    [Fact]
    public void Los_endpoints_del_combo_exigen_sesion()
    {
        Assert.NotEmpty(typeof(GeocodificacionController).GetCustomAttributes(typeof(AuthorizeAttribute), inherit: true));
    }

    // --------------------------------------------------------------- servicio
    // La ubicacion se guarda cifrada: se lee por el servicio, que la descifra.
    private static async Task<FormularioDto> Leer(FormularioService sut, int id) => (await sut.GetByIdAsync(id))!;

    private static (FormularioService Sut, GeocodificadorRegistrador Geo, ResQ.Infrastructure.Data.ResQDbContext Context, FormularioDto Dto) ArmarServicio(
        Func<ResQ.Infrastructure.Data.ResQDbContext, Task<FormularioDto>> sembrar)
    {
        var context = TestDbContextFactory.Create();
        var geo = new GeocodificadorRegistrador { Respuesta = (-34.0, -58.0) };
        var sut = new FormularioService(context, new EncryptionService(Clave), geo);
        return (sut, geo, context, sembrar(context).GetAwaiter().GetResult());
    }

    private static async Task<FormularioDto> DtoDeAlta(ResQ.Infrastructure.Data.ResQDbContext context)
    {
        var estado = new ResQ.Domain.Entities.Estado { Nombre = "Nuevo" };
        var prioridad = new ResQ.Domain.Entities.Prioridad { Nombre = "Alto", Descripcion = "d" };
        var usuario = new ResQ.Domain.Entities.Usuario { Nombre = "A", Apellido = "B", Mail = "a@b.com", Contraseña = "x", IdRol = 1 };
        var entidad = new ResQ.Domain.Entities.Entidad { Nombre = "Escuela" };
        context.AddRange(estado, prioridad, usuario, entidad);
        await context.SaveChangesAsync();

        return new FormularioDto
        {
            NombreSolicitante = "s", MailSolicitante = "s@s.com", TelefonoSolicitante = "1", NombreMenor = "Sofía", DNI = "45123678",
            Calle = "Mármol", Altura = "4072", CodigoPostal = "1754",
            IdEstado = estado.Id, IdPrioridad = prioridad.Id, IdUsuarioResponsable = usuario.Id, EntidadId = entidad.Id
        };
    }

    [Fact]
    public async Task Un_caso_con_punto_y_partido_elegidos_guarda_ese_punto_sin_buscarlo_de_nuevo()
    {
        var (sut, geo, context, dto) = ArmarServicio(DtoDeAlta);
        dto.Latitud = -34.685; dto.Longitud = -58.577; dto.Localidad = "La Matanza"; dto.IdDepartamentoGeoref = "06427";

        await sut.CreateAsync(dto);

        var caso = context.Formulario.Single();
        var leido = await Leer(sut, caso.Id);
        Assert.Equal((-34.685, -58.577), (leido.Latitud!.Value, leido.Longitud!.Value));
        Assert.Equal("La Matanza", leido.Localidad);
        Assert.Equal("06427", leido.IdDepartamentoGeoref);
        Assert.Empty(geo.Pedidos);
    }

    [Fact]
    public async Task Un_caso_sin_partido_elegido_se_ubica_por_texto_como_antes()
    {
        var (sut, geo, context, dto) = ArmarServicio(DtoDeAlta);
        dto.Latitud = -1; dto.Longitud = -1;   // un punto suelto, sin partido, no vale

        await sut.CreateAsync(dto);

        var punto = await Leer(sut, context.Formulario.Single().Id);
        Assert.Equal((-34.0, -58.0), (punto.Latitud!.Value, punto.Longitud!.Value));
        Assert.Equal("Mármol 4072, San Miguel, Buenos Aires, Argentina", Assert.Single(geo.Pedidos));
    }

    [Fact]
    public async Task Al_cambiar_la_direccion_con_un_partido_elegido_se_guarda_el_punto_elegido_y_queda_en_el_historial()
    {
        var (sut, geo, context, dto) = ArmarServicio(DtoDeAlta);
        var creado = await sut.CreateAsync(dto);
        geo.Pedidos.Clear();

        creado.Calle = "Otra calle";
        creado.Latitud = -34.6; creado.Longitud = -58.5; creado.Localidad = "Almirante Brown"; creado.IdDepartamentoGeoref = "06028";
        await sut.UpdateAsync(creado, usuarioActualId: 1);

        var caso = context.Formulario.Single();
        var leido = await Leer(sut, caso.Id);
        Assert.Equal((-34.6, -58.5), (leido.Latitud!.Value, leido.Longitud!.Value));
        Assert.Equal("Almirante Brown", leido.Localidad);
        Assert.Empty(geo.Pedidos);
        Assert.Contains(context.HistorialDetalle, d => d.CampoModificado == "Localidad" && new EncryptionService(Clave).Decrypt(d.ValorNuevo) == "Almirante Brown");
    }

    [Fact]
    public async Task Al_cambiar_la_direccion_a_mano_sin_partido_se_busca_por_texto_y_se_pierde_el_partido_anterior()
    {
        var (sut, geo, context, dto) = ArmarServicio(DtoDeAlta);
        dto.Latitud = -34.685; dto.Longitud = -58.577; dto.Localidad = "La Matanza"; dto.IdDepartamentoGeoref = "06427";
        var creado = await sut.CreateAsync(dto);
        geo.Pedidos.Clear();

        creado.Calle = "Escrita a mano";
        creado.Localidad = null; creado.IdDepartamentoGeoref = null; creado.Latitud = null; creado.Longitud = null;
        await sut.UpdateAsync(creado, usuarioActualId: 1);

        var caso = context.Formulario.Single();
        Assert.Null(caso.Localidad);
        Assert.Null(caso.IdDepartamentoGeoref);
        var leido = await Leer(sut, caso.Id);
        Assert.Equal((-34.0, -58.0), (leido.Latitud!.Value, leido.Longitud!.Value));
        Assert.Equal("Escrita a mano 4072, San Miguel, Buenos Aires, Argentina", Assert.Single(geo.Pedidos));
    }

    [Fact]
    public async Task Si_la_direccion_no_cambio_el_punto_no_se_toca()
    {
        var (sut, geo, context, dto) = ArmarServicio(DtoDeAlta);
        dto.Latitud = -34.685; dto.Longitud = -58.577; dto.Localidad = "La Matanza"; dto.IdDepartamentoGeoref = "06427";
        var creado = await sut.CreateAsync(dto);

        creado.NombreMenor = "Otro nombre";
        creado.Latitud = 5; creado.Longitud = 5;   // un punto distinto, pero sin cambio de direccion: no se aplica
        await sut.UpdateAsync(creado, usuarioActualId: 1);

        var punto = await Leer(sut, context.Formulario.Single().Id);
        Assert.Equal((-34.685, -58.577), (punto.Latitud!.Value, punto.Longitud!.Value));
        Assert.Empty(geo.Pedidos);
    }

    // --------------------------------------------------------------- detalle (modal)
    [Fact]
    public async Task Guardar_el_detalle_conserva_el_partido_y_el_punto_elegidos()
    {
        var m = await FiltroYBuscadorTests.Sembrar();
        var controller = FiltroYBuscadorTests.CrearController(m.Context, m.Ana, RolesSistema.Administrador);

        var resultado = await controller.GuardarDetalle(new DetalleSituacionRequest
        {
            Id = m.CasoDeAna.Id, NombreMenor = "Sofía Gómez", DNI = "45123678", FechaNacimiento = DateTime.Today.AddYears(-6),
            Calle = "Mármol", Altura = "4072", CodigoPostal = "1754",
            IdUsuarioResponsable = m.Ana.Id, IdEstado = m.CasoDeAna.IdEstado, IdPrioridad = m.CasoDeAna.IdPrioridad,
            Latitud = -34.685, Longitud = -58.577, Localidad = "La Matanza", IdDepartamentoGeoref = "06427"
        });

        Assert.True(Propiedad<bool>(Assert.IsType<JsonResult>(resultado).Value!, "success"));
        var caso = m.Context.Formulario.Single(f => f.Id == m.CasoDeAna.Id);
        var servicio = new FormularioService(m.Context, new EncryptionService(Clave), new GeocodificadorRegistrador());
        var leido = await Leer(servicio, caso.Id);
        Assert.Equal((-34.685, -58.577), (leido.Latitud!.Value, leido.Longitud!.Value));
        Assert.Equal("La Matanza", leido.Localidad);
        Assert.Equal("06427", leido.IdDepartamentoGeoref);
    }

    // --------------------------------------------------------------- responsable
    private static DetalleSituacionRequest DetalleCon(FiltroYBuscadorTests.Mundo m, int responsableId) => new()
    {
        Id = m.CasoDeAna.Id, NombreMenor = "Sofía Gómez", DNI = "45123678", FechaNacimiento = DateTime.Today.AddYears(-6),
        Calle = "Mármol", Altura = "4072", CodigoPostal = "1754",
        IdUsuarioResponsable = responsableId, IdEstado = m.CasoDeAna.IdEstado, IdPrioridad = m.CasoDeAna.IdPrioridad
    };

    [Fact]
    public async Task El_administrador_puede_dejar_el_caso_sin_asignar()
    {
        var m = await FiltroYBuscadorTests.Sembrar();
        var controller = FiltroYBuscadorTests.CrearController(m.Context, m.Beto, RolesSistema.Administrador);

        var resultado = await controller.GuardarDetalle(DetalleCon(m, 0));

        Assert.True(Propiedad<bool>(Assert.IsType<JsonResult>(resultado).Value!, "success"));
        Assert.Null(m.Context.Formulario.Single(f => f.Id == m.CasoDeAna.Id).IdUsuarioResponsable);
    }

    [Fact]
    public async Task Un_operador_no_puede_reasignar_el_caso()
    {
        var m = await FiltroYBuscadorTests.Sembrar();
        var controller = FiltroYBuscadorTests.CrearController(m.Context, m.Ana, RolesSistema.Operador);

        await controller.GuardarDetalle(DetalleCon(m, m.Beto.Id));
        await controller.GuardarDetalle(DetalleCon(m, 0));

        Assert.Equal(m.Ana.Id, m.Context.Formulario.Single(f => f.Id == m.CasoDeAna.Id).IdUsuarioResponsable);
    }

    [Theory]
    [InlineData(120, 0, "06427", false)]
    [InlineData(0, 200, "06427", false)]
    [InlineData(-34.6, -58.5, "abc", false)]
    [InlineData(-34.6, -58.5, "06427", true)]
    [InlineData(-34.6, -58.5, "", true)]
    public void El_pedido_rechaza_coordenadas_o_partidos_con_formato_invalido(double lat, double lng, string depto, bool valido)
    {
        var request = new DetalleSituacionRequest
        {
            NombreMenor = "x", DNI = "45123678", FechaNacimiento = DateTime.Today.AddYears(-6), Altura = "1", CodigoPostal = "1754",
            IdUsuarioResponsable = 1, IdEstado = 1, IdPrioridad = 1, Latitud = lat, Longitud = lng, IdDepartamentoGeoref = depto
        };

        Assert.Equal(valido, Validator.TryValidateObject(request, new ValidationContext(request), new List<ValidationResult>(), validateAllProperties: true));
    }

    // --------------------------------------------------------------- cifrado
    [Fact]
    public async Task La_ubicacion_se_guarda_cifrada_y_se_lee_en_numeros()
    {
        var (sut, _, context, dto) = ArmarServicio(DtoDeAlta);
        dto.Latitud = -34.685264538528685; dto.Longitud = -58.57738013917476;
        dto.Localidad = "La Matanza"; dto.IdDepartamentoGeoref = "06427";

        var creado = await sut.CreateAsync(dto);

        var fila = context.Formulario.Single();
        Assert.All(new[] { fila.Latitud, fila.Longitud, fila.Localidad, fila.IdDepartamentoGeoref },
            valor => Assert.StartsWith("ENC:", valor));
        Assert.Equal(-34.685264538528685, creado.Latitud);      // sin perder decimales
        Assert.Equal(-58.57738013917476, creado.Longitud);
        Assert.Equal("La Matanza", creado.Localidad);
    }

    [Fact]
    public async Task Un_caso_sin_ubicacion_guarda_nulos_y_no_cifra_nada()
    {
        var (sut, geo, context, dto) = ArmarServicio(DtoDeAlta);
        geo.Respuesta = null;

        await sut.CreateAsync(dto);

        var fila = context.Formulario.Single();
        Assert.Null(fila.Latitud);
        Assert.Null(fila.Longitud);
        Assert.Null(fila.Localidad);
    }

    [Fact]
    public async Task El_cambio_de_localidad_queda_en_el_historial_cifrado_pero_se_lee_legible()
    {
        var (sut, _, context, dto) = ArmarServicio(DtoDeAlta);
        var creado = await sut.CreateAsync(dto);

        creado.Localidad = "Bella Vista, San Miguel"; creado.IdDepartamentoGeoref = "06760";
        creado.Latitud = -34.55; creado.Longitud = -58.68;
        await sut.UpdateAsync(creado, usuarioActualId: 1);

        var detalle = context.HistorialDetalle.Single(d => d.CampoModificado == "Localidad");
        Assert.StartsWith("ENC:", detalle.ValorNuevo);
        var legible = (await new HistorialService(context, new EncryptionService(Clave)).GetPorFormularioAsync(creado.Id))
            .SelectMany(h => h.Detalles).Single(d => d.CampoModificado == "Localidad");
        Assert.Equal("Bella Vista, San Miguel", legible.ValorNuevo);
    }

    [Fact]
    public async Task Un_dato_viejo_en_claro_se_lee_bien_y_el_mantenimiento_lo_cifra()
    {
        var (sut, _, context, dto) = ArmarServicio(DtoDeAlta);
        var creado = await sut.CreateAsync(dto);
        var fila = context.Formulario.Single(f => f.Id == creado.Id);
        fila.Latitud = "-34.5"; fila.Longitud = "-58.7"; fila.Localidad = "San Miguel"; fila.IdDepartamentoGeoref = "06760";
        await context.SaveChangesAsync();

        var antes = await Leer(sut, creado.Id);
        Assert.Equal((-34.5, -58.7), (antes.Latitud!.Value, antes.Longitud!.Value));

        await new MantenimientoService(context, new EncryptionService(Clave), Path.GetTempPath()).CifrarDatosEnClaroAsync();

        Assert.All(new[] { fila.Latitud, fila.Longitud, fila.Localidad, fila.IdDepartamentoGeoref }, v => Assert.StartsWith("ENC:", v));
        var despues = await Leer(sut, creado.Id);
        Assert.Equal((-34.5, -58.7), (despues.Latitud!.Value, despues.Longitud!.Value));
        Assert.Equal("San Miguel", despues.Localidad);
    }

    [Fact]
    public async Task El_mantenimiento_no_borra_el_contenido_cifrado_que_guarda_el_historial()
    {
        // Antes redactaba "Comentarios" en cada arranque y se perdia lo que HIS-01 guarda cifrado.
        var (sut, _, context, dto) = ArmarServicio(DtoDeAlta);
        var creado = await sut.CreateAsync(dto);
        creado.Comentarios = "Texto nuevo del caso";
        await sut.UpdateAsync(creado, usuarioActualId: 1);
        var enc = new EncryptionService(Clave);
        var antes = context.HistorialDetalle.Single(d => d.CampoModificado == "Comentarios").ValorNuevo;

        await new MantenimientoService(context, enc, Path.GetTempPath()).CifrarDatosEnClaroAsync();

        var detalle = context.HistorialDetalle.Single(d => d.CampoModificado == "Comentarios");
        Assert.Equal(antes, detalle.ValorNuevo);
        Assert.Equal("Texto nuevo del caso", enc.Decrypt(detalle.ValorNuevo));
    }

    [Fact]
    public async Task El_mantenimiento_cifra_el_comentario_que_haya_quedado_en_claro_en_el_historial()
    {
        var (_, _, context, dto) = ArmarServicio(DtoDeAlta);
        var historial = new ResQ.Domain.Entities.Historial { IdFormulario = 1, IdUsuario = 1, FechaCambio = DateTime.Now, Comentario = "x" };
        context.Historial.Add(historial);
        await context.SaveChangesAsync();
        context.HistorialDetalle.Add(new ResQ.Domain.Entities.HistorialDetalle
        {
            IdHistorial = historial.Id, CampoModificado = "Comentarios", ValorAnterior = "texto viejo", ValorNuevo = "(dato sensible)"
        });
        await context.SaveChangesAsync();
        var enc = new EncryptionService(Clave);

        await new MantenimientoService(context, enc, Path.GetTempPath()).CifrarDatosEnClaroAsync();

        var detalle = context.HistorialDetalle.Single();
        Assert.StartsWith("ENC:", detalle.ValorAnterior);
        Assert.Equal("texto viejo", enc.Decrypt(detalle.ValorAnterior));
        Assert.Equal("(dato sensible)", enc.Decrypt(detalle.ValorNuevo));
    }
}
