using ResQ.Application.Services;
using ResQ.Domain.Entities;

namespace ResQ.Tests.Application;

public class CatalogoServiceTests
{
    [Fact]
    public async Task GetEstadoInicialAsync_usa_la_marca_EsInicial_y_no_el_nombre()
    {
        // Regresion de DT-05: antes se buscaba "Sin Asignación" por nombre, y
        // renombrar el estado dejaba al sistema sin poder dar de alta casos.
        using var context = TestDbContextFactory.Create();
        context.Estado.AddRange(
            new Estado { Nombre = "Nuevo nombre para el inicial", Orden = 1, EsInicial = true },
            new Estado { Nombre = "Sin Asignación", Orden = 2 });
        await context.SaveChangesAsync();

        var inicial = await new CatalogoService(context).GetEstadoInicialAsync();

        Assert.NotNull(inicial);
        Assert.Equal("Nuevo nombre para el inicial", inicial.Nombre);
    }

    [Fact]
    public async Task GetEstadoInicialAsync_sin_ninguno_marcado_devuelve_null()
    {
        using var context = TestDbContextFactory.Create();
        context.Estado.Add(new Estado { Nombre = "Sin Asignación" });
        await context.SaveChangesAsync();

        Assert.Null(await new CatalogoService(context).GetEstadoInicialAsync());
    }

    [Fact]
    public async Task GetEstadosAsync_respeta_el_orden_definido_en_la_base()
    {
        // El orden de las columnas del tablero sale de Estado.Orden, no del Id
        // ni del orden de insercion.
        using var context = TestDbContextFactory.Create();
        context.Estado.AddRange(
            new Estado { Nombre = "Terminado", Orden = 3, EsFinal = true, ColorHex = "#198754" },
            new Estado { Nombre = "Sin Asignación", Orden = 1, EsInicial = true },
            new Estado { Nombre = "En Progreso", Orden = 2, ColorBootstrap = "primary" });
        await context.SaveChangesAsync();

        var estados = await new CatalogoService(context).GetEstadosAsync();

        Assert.Equal(new[] { "Sin Asignación", "En Progreso", "Terminado" }, estados.Select(e => e.Nombre));
        Assert.Equal("#198754", estados[2].ColorHex);
        Assert.True(estados[2].EsFinal);
        Assert.Equal("primary", estados[1].ColorBootstrap);
    }

    [Fact]
    public async Task GetPrioridadesAsync_respeta_el_orden_y_expone_si_es_critica()
    {
        using var context = TestDbContextFactory.Create();
        context.Prioridad.AddRange(
            new Prioridad { Nombre = "Bajo", Descripcion = "-", Orden = 2 },
            new Prioridad { Nombre = "Crítico", Descripcion = "-", Orden = 1, EsCritica = true, ColorBootstrap = "danger" });
        await context.SaveChangesAsync();

        var prioridades = await new CatalogoService(context).GetPrioridadesAsync();

        Assert.Equal("Crítico", prioridades[0].Nombre);
        Assert.True(prioridades[0].EsCritica);
        Assert.Equal("danger", prioridades[0].ColorBootstrap);
    }
}
