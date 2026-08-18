using ResQ.Application.DTOs;
using ResQ.Application.Services;
using ResQ.Domain.Entities;
using ResQ.Infrastructure.Data;

namespace ResQ.Tests.Application;

public class FormularioServiceTests
{
    private static FormularioService CrearSut(ResQDbContext context) =>
        new(context, new EncryptionService("clave-de-prueba-para-los-tests-32b"));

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
        await sut.UpdateAsync(creado);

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

        await sut.UpdateAsync(dto); // no deberia tirar excepcion

        Assert.Empty(context.Formulario);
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

        var historial = context.Historial.Single(h => h.IdFormulario == creado.Id);
        Assert.Equal(5, historial.IdUsuario);
        Assert.Equal("Pasa a en progreso", historial.Comentario);

        var detalle = context.HistorialDetalle.Single(d => d.IdHistorial == historial.Id);
        Assert.Equal("IdEstado", detalle.CampoModificado);
        Assert.Equal(creado.IdEstado.ToString(), detalle.ValorAnterior);
        Assert.Equal((creado.IdEstado + 1).ToString(), detalle.ValorNuevo);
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
}
