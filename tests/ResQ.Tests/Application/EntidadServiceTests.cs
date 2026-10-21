using ResQ.Application.DTOs;
using ResQ.Application.Services;
using ResQ.Domain.Entities;
using ResQ.Infrastructure.Data;

namespace ResQ.Tests.Application;

public class EntidadServiceTests
{
    private static EntidadService CrearSut(ResQDbContext context) => new(context);

    [Fact]
    public async Task GetPaginadoAsync_excluye_las_entidades_genericas()
    {
        // Las genericas son valores de sistema, no instituciones que la oficina
        // administre: no deben aparecer en el ABM.
        using var context = TestDbContextFactory.Create();
        context.Entidad.AddRange(
            new Entidad { Nombre = "Escuela N° 5", EsGenerica = false },
            new Entidad { Nombre = "Sin especificar", EsGenerica = true });
        await context.SaveChangesAsync();

        var (entidades, total) = await CrearSut(context).GetPaginadoAsync(1, 10);

        Assert.Equal(1, total);
        Assert.Equal("Escuela N° 5", entidades.Single().Nombre);
    }

    [Fact]
    public async Task GetPaginadoAsync_pagina_en_la_consulta_y_ordena_por_nombre()
    {
        using var context = TestDbContextFactory.Create();
        foreach (var nombre in new[] { "Zulema", "Alfa", "Media" })
            context.Entidad.Add(new Entidad { Nombre = nombre, EsGenerica = false });
        await context.SaveChangesAsync();

        var (primera, total) = await CrearSut(context).GetPaginadoAsync(pagina: 1, tamanoPagina: 2);

        Assert.Equal(3, total);
        Assert.Equal(new[] { "Alfa", "Media" }, primera.Select(e => e.Nombre));
    }

    [Fact]
    public async Task CreateAsync_guarda_la_entidad_como_no_generica()
    {
        using var context = TestDbContextFactory.Create();

        var creada = await CrearSut(context).CreateAsync(new EntidadDto
        {
            Nombre = "Hospital Central",
            Direccion = "Av. Siempre Viva 123",
            Telefono = "011-4444-5555",
            Mail = "hospital@sanmiguel.gob.ar"
        });

        Assert.True(creada.Id > 0);
        var guardada = context.Entidad.Single();
        Assert.False(guardada.EsGenerica);
        Assert.Equal("Hospital Central", guardada.Nombre);
    }

    [Fact]
    public async Task UpdateAsync_modifica_los_campos_y_devuelve_true()
    {
        using var context = TestDbContextFactory.Create();
        var entidad = new Entidad { Nombre = "Nombre viejo", EsGenerica = false };
        context.Entidad.Add(entidad);
        await context.SaveChangesAsync();

        var resultado = await CrearSut(context).UpdateAsync(new EntidadDto
        {
            Id = entidad.Id,
            Nombre = "Nombre nuevo",
            Telefono = "011-1111-2222"
        });

        Assert.True(resultado);
        var actualizada = context.Entidad.Single();
        Assert.Equal("Nombre nuevo", actualizada.Nombre);
        Assert.Equal("011-1111-2222", actualizada.Telefono);
    }

    [Fact]
    public async Task UpdateAsync_con_id_inexistente_devuelve_false()
    {
        using var context = TestDbContextFactory.Create();

        var resultado = await CrearSut(context).UpdateAsync(new EntidadDto { Id = 999, Nombre = "X" });

        Assert.False(resultado);
    }

    [Fact]
    public async Task DeleteAsync_sin_casos_asociados_elimina_la_entidad()
    {
        using var context = TestDbContextFactory.Create();
        var entidad = new Entidad { Nombre = "Sin uso", EsGenerica = false };
        context.Entidad.Add(entidad);
        await context.SaveChangesAsync();

        var (exito, motivo) = await CrearSut(context).DeleteAsync(entidad.Id);

        Assert.True(exito);
        Assert.Null(motivo);
        Assert.Empty(context.Entidad);
    }

    [Fact]
    public async Task DeleteAsync_con_casos_asociados_no_elimina_y_dice_cuantos_hay()
    {
        // Regresion: Formulario.EntidadId tiene DeleteBehavior.Restrict, asi que
        // antes de este fix borrar una institucion con casos cargados llegaba
        // como SqlException sin manejar (Internal Server Error).
        using var context = TestDbContextFactory.Create();
        var entidad = new Entidad { Nombre = "Escuela con casos", EsGenerica = false };
        context.Entidad.Add(entidad);
        await context.SaveChangesAsync();

        context.Formulario.AddRange(
            CrearFormulario(entidad.Id),
            CrearFormulario(entidad.Id));
        await context.SaveChangesAsync();

        var (exito, motivo) = await CrearSut(context).DeleteAsync(entidad.Id);

        Assert.False(exito);
        Assert.Contains("Escuela con casos", motivo);
        Assert.Contains("2 casos asociados", motivo);
        Assert.Single(context.Entidad);
    }

    [Fact]
    public async Task DeleteAsync_con_un_solo_caso_usa_el_singular()
    {
        using var context = TestDbContextFactory.Create();
        var entidad = new Entidad { Nombre = "Una sola", EsGenerica = false };
        context.Entidad.Add(entidad);
        await context.SaveChangesAsync();
        context.Formulario.Add(CrearFormulario(entidad.Id));
        await context.SaveChangesAsync();

        var (_, motivo) = await CrearSut(context).DeleteAsync(entidad.Id);

        Assert.Contains("1 caso asociado", motivo);
    }

    [Fact]
    public async Task DeleteAsync_con_id_inexistente_no_falla()
    {
        using var context = TestDbContextFactory.Create();

        var (exito, motivo) = await CrearSut(context).DeleteAsync(999);

        Assert.True(exito);
        Assert.Null(motivo);
    }

    private static Formulario CrearFormulario(int entidadId) => new()
    {
        NombreSolicitante = "X",
        MailSolicitante = "x@x.com",
        TelefonoSolicitante = "123",
        Altura = "1",
        CodigoPostal = "1000",
        IdEstado = 1,
        IdUsuarioResponsable = 1,
        IdPrioridad = 1,
        EntidadId = entidadId
    };
}
