using ResQ.Application.DTOs;
using ResQ.Application.Services;
using ResQ.Domain.Entities;
using ResQ.Infrastructure.Data;

namespace ResQ.Tests.Application;

public class FormularioServiceTests
{
    private static FormularioService CrearSut(ResQDbContext context) =>
        new(context, new EncryptionService("clave-de-prueba-para-los-tests-32b"), new ResQ.Tests.Web.FakeGeocodificacionService());

    /// <summary>
    /// Formulario.Estado/Prioridad/UsuarioResponsable/Entidad son FK requeridas
    /// (int, no nullable). El proveedor InMemory de EF Core, a diferencia de SQL
    /// Server, excluye del resultado cualquier fila cuyo Include no encuentre la
    /// entidad relacionada en una FK requerida (en vez de dejar la navegacion en
    /// null). Sin sembrar estos maestros, GetByIdAsync devuelve null para
    /// cualquier formulario recien creado y CreateAsync cae en su fallback
    /// "?? formularioDto", enmascarando el comportamiento real bajo prueba.
    /// </summary>
    private static async Task<FormularioDto> SembrarDtoDeAlta(ResQDbContext context)
    {
        var estado = new Estado { Nombre = "Sin Asignación" };
        var prioridad = new Prioridad { Nombre = "Alto", Descripcion = "Prioridad alta" };
        var usuario = new Usuario
        {
            Nombre = "María", Apellido = "González", Mail = "responsable@resq.org",
            Contraseña = "hash", FechaDeIngreso = DateTime.Now, IdRol = 1
        };
        var entidad = new Entidad { Nombre = "Escuela Primaria N° 5" };

        context.AddRange(estado, prioridad, usuario, entidad);
        await context.SaveChangesAsync();

        return new FormularioDto
        {
            NombreSolicitante = "Carlos Gómez",
            MailSolicitante = "cgomez@gmail.com",
            TelefonoSolicitante = "011-6734-2210",
            NombreMenor = "Sofía Gómez",
            DNI = "45123678",
            Calle = "Rivadavia",
            Altura = "345",
            CodigoPostal = "1704",
            IdEstado = estado.Id,
            IdUsuarioResponsable = usuario.Id,
            IdPrioridad = prioridad.Id,
            EntidadId = entidad.Id
        };
    }

    [Fact]
    public async Task CreateAsync_guarda_los_campos_sensibles_encriptados_en_la_base()
    {
        using var context = TestDbContextFactory.Create();
        var sut = CrearSut(context);
        var dto = await SembrarDtoDeAlta(context);

        await sut.CreateAsync(dto);

        var formularioCrudo = context.Formulario.Single();
        Assert.StartsWith("ENC:", formularioCrudo.DNI);
        Assert.StartsWith("ENC:", formularioCrudo.NombreMenor);
        Assert.StartsWith("ENC:", formularioCrudo.CodigoPostal);
        Assert.DoesNotContain("45123678", formularioCrudo.DNI);
    }

    [Fact]
    public async Task CreateAsync_devuelve_el_dto_con_los_datos_descifrados_y_el_id_real()
    {
        using var context = TestDbContextFactory.Create();
        var sut = CrearSut(context);
        var dto = await SembrarDtoDeAlta(context);

        var creado = await sut.CreateAsync(dto);

        Assert.True(creado.Id > 0);
        Assert.Equal("45123678", creado.DNI);
        Assert.Equal("Sofía Gómez", creado.NombreMenor);
        Assert.Equal("1704", creado.CodigoPostal);
    }

    [Fact]
    public async Task UpdateAsync_actualiza_y_reencripta_los_campos_modificados()
    {
        using var context = TestDbContextFactory.Create();
        var sut = CrearSut(context);
        var dto = await SembrarDtoDeAlta(context);
        var creado = await sut.CreateAsync(dto);

        creado.NombreMenor = "Nombre Corregido";
        creado.DNI = "99887766";
        await sut.UpdateAsync(creado, usuarioActualId: 1);

        var actualizado = await sut.GetByIdAsync(creado.Id);
        Assert.Equal("Nombre Corregido", actualizado!.NombreMenor);
        Assert.Equal("99887766", actualizado.DNI);

        var crudo = context.Formulario.Single(f => f.Id == creado.Id);
        Assert.StartsWith("ENC:", crudo.DNI);
        Assert.DoesNotContain("99887766", crudo.DNI);
    }

    [Fact]
    public async Task UpdateAsync_con_id_inexistente_no_hace_nada_ni_revienta()
    {
        using var context = TestDbContextFactory.Create();
        var sut = CrearSut(context);

        var dto = await SembrarDtoDeAlta(context);
        dto.Id = 999;

        await sut.UpdateAsync(dto, usuarioActualId: 1); // no deberia tirar excepcion

        Assert.Empty(context.Formulario);
    }

    [Fact]
    public async Task UpdateAsync_sin_cambios_reales_no_genera_historial()
    {
        using var context = TestDbContextFactory.Create();
        var sut = CrearSut(context);
        var dto = await SembrarDtoDeAlta(context);
        var creado = await sut.CreateAsync(dto);

        await sut.UpdateAsync(creado, usuarioActualId: 1); // mismos valores, nada cambio

        Assert.Empty(context.Historial.Where(h => h.Comentario != "Alta del caso"));
    }

    [Fact]
    public async Task UpdateAsync_registra_historial_con_valores_reales_en_campos_no_sensibles()
    {
        using var context = TestDbContextFactory.Create();
        var sut = CrearSut(context);
        var dto = await SembrarDtoDeAlta(context);
        var creado = await sut.CreateAsync(dto);

        // Comentarios paso a ser sensible (SEG-06); la mesa de articulacion no lo es.
        creado.MesaArticulacion = "Mesa Zonal Oeste";
        await sut.UpdateAsync(creado, usuarioActualId: 7);

        var historial = context.Historial.Single(h => h.IdFormulario == creado.Id && h.Comentario != "Alta del caso");
        Assert.Equal(7, historial.IdUsuario);

        var detalle = context.HistorialDetalle.Single(d => d.IdHistorial == historial.Id && d.CampoModificado == "MesaArticulacion");
        Assert.Equal("Mesa Zonal Oeste", detalle.ValorNuevo);
    }

    [Fact]
    public async Task UpdateAsync_cifra_los_campos_sensibles_en_el_historial()
    {
        // HIS-01: si el DNI o el nombre del menor quedaran en texto plano en
        // HistorialDetalle, anularian la encriptacion de CRIT-01: cualquiera
        // con acceso al historial veria el dato sin desencriptar nada. Se
        // cifran (recuperables para quien ya tiene acceso al caso) en vez de
        // redactarlos con un texto generico.
        using var context = TestDbContextFactory.Create();
        var enc = new EncryptionService("clave-de-prueba-para-los-tests-32b");
        var sut = CrearSut(context);
        var dto = await SembrarDtoDeAlta(context);
        var creado = await sut.CreateAsync(dto);

        creado.DNI = "11223344";
        await sut.UpdateAsync(creado, usuarioActualId: 1);

        var historial = context.Historial.Single(h => h.IdFormulario == creado.Id && h.Comentario != "Alta del caso");
        var detalle = context.HistorialDetalle.Single(d => d.IdHistorial == historial.Id && d.CampoModificado == "DNI");

        Assert.DoesNotContain("11223344", detalle.ValorNuevo);
        Assert.DoesNotContain("45123678", detalle.ValorAnterior ?? string.Empty);
        Assert.StartsWith("ENC:", detalle.ValorNuevo);
        Assert.Equal("11223344", enc.Decrypt(detalle.ValorNuevo));
        Assert.Equal("45123678", enc.Decrypt(detalle.ValorAnterior));
    }

    [Fact]
    public async Task CambiarEstadoAsync_actualiza_el_estado_y_registra_historial_con_detalle()
    {
        using var context = TestDbContextFactory.Create();
        var sut = CrearSut(context);
        var dto = await SembrarDtoDeAlta(context);
        var creado = await sut.CreateAsync(dto); // IdEstado inicial = el Estado sembrado

        await sut.CambiarEstadoAsync(creado.Id, nuevoEstadoId: creado.IdEstado + 1, usuarioId: 5, comentario: "Pasa a en progreso");

        var actualizado = context.Formulario.Single(f => f.Id == creado.Id);
        Assert.Equal(creado.IdEstado + 1, actualizado.IdEstado);

        var historial = context.Historial.Single(h => h.IdFormulario == creado.Id && h.Comentario != "Alta del caso");
        Assert.Equal(5, historial.IdUsuario);
        Assert.Equal("Pasa a en progreso", historial.Comentario);

        var detalle = context.HistorialDetalle.Single(d => d.IdHistorial == historial.Id);
        Assert.Equal("IdEstado", detalle.CampoModificado);
        Assert.Equal(creado.IdEstado.ToString(), detalle.ValorAnterior);
        Assert.Equal((creado.IdEstado + 1).ToString(), detalle.ValorNuevo);
    }

    /// <summary>MAPA-01: el alta geocodifica la direccion y guarda las coordenadas.</summary>
    [Fact]
    public async Task CreateAsync_guarda_las_coordenadas_geocodificadas()
    {
        using var context = TestDbContextFactory.Create();
        var sut = new FormularioService(context, new EncryptionService("clave-de-prueba-para-los-tests-32b"),
            new ResQ.Tests.Web.FakeGeocodificacionService((-34.5, -58.7)));
        var dto = await SembrarDtoDeAlta(context);

        var creado = await sut.CreateAsync(dto);

        Assert.Equal(-34.5, creado.Latitud);
        Assert.Equal(-58.7, creado.Longitud);
    }

    /// <summary>MAPA-01: si la direccion no geocodifico, el caso se guarda igual, sin coordenadas.</summary>
    [Fact]
    public async Task CreateAsync_no_falla_si_no_se_pudo_geocodificar()
    {
        using var context = TestDbContextFactory.Create();
        var sut = new FormularioService(context, new EncryptionService("clave-de-prueba-para-los-tests-32b"),
            new ResQ.Tests.Web.FakeGeocodificacionService());
        var dto = await SembrarDtoDeAlta(context);

        var creado = await sut.CreateAsync(dto);

        Assert.Null(creado.Latitud);
        Assert.Null(creado.Longitud);
    }

    /// <summary>MAPA-01: editar sin tocar la direccion no vuelve a geocodificar.</summary>
    [Fact]
    public async Task UpdateAsync_no_regeocodifica_si_la_direccion_no_cambio()
    {
        using var context = TestDbContextFactory.Create();
        var geo = new ResQ.Tests.Web.FakeGeocodificacionService((-34.5, -58.7));
        var sut = new FormularioService(context, new EncryptionService("clave-de-prueba-para-los-tests-32b"), geo);
        var dto = await SembrarDtoDeAlta(context);
        var creado = await sut.CreateAsync(dto);

        creado.NombreMenor = "Otro nombre"; // no toca calle/altura/CP
        await sut.UpdateAsync(creado, usuarioActualId: 1);

        var actualizado = context.Formulario.Single(f => f.Id == creado.Id);
        Assert.Equal(-34.5, actualizado.Latitud);
        Assert.Equal(-58.7, actualizado.Longitud);
    }

    /// <summary>EST-AUTO: base de la transicion automatica de estado.</summary>
    [Fact]
    public async Task GetIdsSinActualizarAsync_solo_trae_casos_del_estado_pedido_y_vencidos()
    {
        using var context = TestDbContextFactory.Create();
        var sut = CrearSut(context);
        var dto = await SembrarDtoDeAlta(context);
        var vencido = await sut.CreateAsync(dto);
        var dto2 = await SembrarDtoDeAlta(context);
        dto2.IdEstado = vencido.IdEstado; // mismo estado que el primero, a proposito
        var reciente = await sut.CreateAsync(dto2);

        // "Alta del caso" quedo con FechaCambio = ahora; se lo retrocede a mano
        // para simular un caso viejo sin ninguna actividad nueva.
        context.Historial.Single(h => h.IdFormulario == vencido.Id).FechaCambio = DateTime.Now.AddDays(-10);
        await context.SaveChangesAsync();

        var otroEstado = new Estado { Nombre = "Otro estado" };
        context.Add(otroEstado);
        await context.SaveChangesAsync();

        var vencidos = await sut.GetIdsSinActualizarAsync(vencido.IdEstado, diasSinActividad: 5);

        Assert.Contains(vencido.Id, vencidos);
        Assert.DoesNotContain(reciente.Id, vencidos);
        Assert.Empty(await sut.GetIdsSinActualizarAsync(otroEstado.Id, diasSinActividad: 5));
    }

    [Fact]
    public async Task AsignarResponsableAsync_registra_historial_de_la_reasignacion()
    {
        using var context = TestDbContextFactory.Create();
        var sut = CrearSut(context);
        var dto = await SembrarDtoDeAlta(context);
        var creado = await sut.CreateAsync(dto); // responsable inicial: el usuario sembrado

        var nuevoResponsable = new Usuario
        {
            Nombre = "Juan", Apellido = "Pérez", Mail = "juan@resq.org",
            Contraseña = "hash", FechaDeIngreso = DateTime.Now, IdRol = 3
        };
        context.Usuario.Add(nuevoResponsable);
        await context.SaveChangesAsync();

        await sut.AsignarResponsableAsync(creado.Id, nuevoResponsable.Id, usuarioActualId: 1);

        var actualizado = context.Formulario.Single(f => f.Id == creado.Id);
        Assert.Equal(nuevoResponsable.Id, actualizado.IdUsuarioResponsable);

        var historial = context.Historial.Single(h => h.IdFormulario == creado.Id && h.Comentario != "Alta del caso");
        Assert.Equal(1, historial.IdUsuario); // quien hizo el cambio, no el nuevo responsable
        Assert.Equal("Reasignación de responsable", historial.Comentario);

        var detalle = context.HistorialDetalle.Single(d => d.IdHistorial == historial.Id);
        Assert.Equal("IdUsuarioResponsable", detalle.CampoModificado);
        Assert.Equal(creado.IdUsuarioResponsable.ToString(), detalle.ValorAnterior);
        Assert.Equal(nuevoResponsable.Id.ToString(), detalle.ValorNuevo);
    }

    [Fact]
    public async Task AsignarResponsableAsync_al_mismo_responsable_no_genera_historial()
    {
        using var context = TestDbContextFactory.Create();
        var sut = CrearSut(context);
        var dto = await SembrarDtoDeAlta(context);
        var creado = await sut.CreateAsync(dto);

        await sut.AsignarResponsableAsync(creado.Id, creado.IdUsuarioResponsable, usuarioActualId: 1);

        Assert.Empty(context.Historial.Where(h => h.Comentario != "Alta del caso"));
    }

    [Fact]
    public async Task GetByIdAsync_agrupa_los_criterios_seleccionados_por_grupo()
    {
        // Regresion de CRIT-06: si el mapeo de FK Criterio->Grupo se rompe,
        // formulario.FormularioCriterio.Criterio.Grupo vuelve null y esta
        // agrupacion queda vacia en silencio.
        using var context = TestDbContextFactory.Create();
        var grupo = new Grupo { Nombre = "Vulnerabilidad Familiar" };
        context.Grupo.Add(grupo);
        await context.SaveChangesAsync();

        var criterio = new Criterio { IdGrupo = grupo.Id, Descripcion = "Ausentismo escolar reiterado" };
        context.Criterio.Add(criterio);
        await context.SaveChangesAsync();

        var sut = CrearSut(context);
        var dto = await SembrarDtoDeAlta(context);
        var creado = await sut.CreateAsync(dto);

        context.FormularioCriterio.Add(new FormularioCriterio { IdFormulario = creado.Id, IdCriterio = criterio.Id });
        await context.SaveChangesAsync();

        var conCriterios = await sut.GetByIdAsync(creado.Id);

        Assert.Equal("Vulnerabilidad Familiar", conCriterios!.TipoGrupo);
        Assert.True(conCriterios.CriteriosPorGrupo.ContainsKey("Vulnerabilidad Familiar"));
        Assert.Contains("Ausentismo escolar reiterado", conCriterios.CriteriosPorGrupo["Vulnerabilidad Familiar"]);
    }

    [Fact]
    public async Task UpdateAsync_registra_el_cambio_de_fecha_de_nacimiento()
    {
        using var context = TestDbContextFactory.Create();
        var sut = CrearSut(context);
        var dto = await SembrarDtoDeAlta(context);
        dto.FechaNacimiento = new DateTime(2015, 7, 22);
        var creado = await sut.CreateAsync(dto);

        creado.FechaNacimiento = new DateTime(2016, 1, 10);
        await sut.UpdateAsync(creado, usuarioActualId: 1);

        var detalle = Assert.Single(context.HistorialDetalle.ToList());
        Assert.Equal("FechaNacimiento", detalle.CampoModificado);
        Assert.Equal("22/07/2015", detalle.ValorAnterior);
        Assert.Equal("10/01/2016", detalle.ValorNuevo);
    }

    [Fact]
    public async Task CreateAsync_deja_el_alta_como_primera_entrada_del_historial()
    {
        using var context = TestDbContextFactory.Create();
        var sut = CrearSut(context);
        var dto = await SembrarDtoDeAlta(context);

        var creado = await sut.CreateAsync(dto);

        var alta = Assert.Single(context.Historial.Where(h => h.IdFormulario == creado.Id));
        Assert.Equal("Alta del caso", alta.Comentario);
        Assert.Equal(dto.IdUsuarioResponsable, alta.IdUsuario);
    }

    [Fact]
    public async Task ReemplazarCriterios_con_usuario_registra_agregados_y_quitados()
    {
        using var context = TestDbContextFactory.Create();
        var sut = CrearSut(context);
        var creado = await sut.CreateAsync(await SembrarDtoDeAlta(context));
        var grupo = new Grupo { Nombre = "Salud" };
        context.Add(grupo);
        await context.SaveChangesAsync();
        var a = new Criterio { IdGrupo = grupo.Id, Descripcion = "Ausentismo" };
        var b = new Criterio { IdGrupo = grupo.Id, Descripcion = "Desnutricion" };
        context.AddRange(a, b);
        await context.SaveChangesAsync();
        await sut.ReemplazarCriteriosAsync(creado.Id, new[] { a.Id });            // alta: sin usuario, sin historial

        await sut.ReemplazarCriteriosAsync(creado.Id, new[] { b.Id }, usuarioActualId: 1);

        var historial = context.Historial.Single(h => h.Comentario == "Criterios de evaluación modificados");
        var detalles = context.HistorialDetalle.Where(d => d.IdHistorial == historial.Id).ToList();
        Assert.Contains(detalles, d => d.CampoModificado == "Criterio agregado" && d.ValorNuevo == "Desnutricion");
        Assert.Contains(detalles, d => d.CampoModificado == "Criterio quitado" && d.ValorAnterior == "Ausentismo");
    }
}
