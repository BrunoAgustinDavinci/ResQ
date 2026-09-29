using ResQ.Application.DTOs;
using ResQ.Application.Services;
using ResQ.Domain.Entities;
using ResQ.Infrastructure.Data;

namespace ResQ.Tests.Application;

/// <summary>ABM-01: reglas del ABM de tablas maestras.</summary>
public class AdministracionServiceTests
{
    private static async Task<(Estado Inicial, Estado Otro, Prioridad Prioridad, Usuario Usuario, Entidad Entidad)> Sembrar(ResQDbContext context)
    {
        var inicial = new Estado { Nombre = "Sin Asignación", Orden = 1, EsInicial = true };
        var otro = new Estado { Nombre = "En Progreso", Orden = 2 };
        var prioridad = new Prioridad { Nombre = "Alto", Descripcion = "x", Orden = 1 };
        var usuario = new Usuario { Nombre = "Ana", Apellido = "López", Mail = "a@resq.org", Contraseña = "x", IdRol = 1 };
        var entidad = new Entidad { Nombre = "Escuela N° 5" };
        context.AddRange(inicial, otro, prioridad, usuario, entidad);
        await context.SaveChangesAsync();
        return (inicial, otro, prioridad, usuario, entidad);
    }

    private static Formulario CasoEn(Estado estado, Prioridad prioridad, Usuario usuario, Entidad entidad) => new()
    {
        NombreSolicitante = "s", MailSolicitante = "s", TelefonoSolicitante = "s", Altura = "1", CodigoPostal = "1",
        IdEstado = estado.Id, IdPrioridad = prioridad.Id, IdUsuarioResponsable = usuario.Id, EntidadId = entidad.Id
    };

    [Fact]
    public async Task Alta_y_edicion_de_un_estado()
    {
        using var context = TestDbContextFactory.Create();
        var sut = new AdministracionService(context);
        await Sembrar(context);

        Assert.True((await sut.GuardarEstadoAsync(new EstadoMaestroDto
        {
            Nombre = "Derivado", Orden = 5, ColorBootstrap = "info", ColorHex = "#0dcaf0"
        })).Exito);

        var creado = (await sut.GetEstadosAsync()).Single(e => e.Nombre == "Derivado");
        creado.Nombre = "Derivado a otro organismo";
        Assert.True((await sut.GuardarEstadoAsync(creado)).Exito);

        Assert.Contains(await sut.GetEstadosAsync(), e => e.Nombre == "Derivado a otro organismo");
    }

    [Fact]
    public async Task No_se_puede_quedar_sin_estado_inicial()
    {
        using var context = TestDbContextFactory.Create();
        var sut = new AdministracionService(context);
        var (inicial, _, _, _, _) = await Sembrar(context);

        var dto = (await sut.GetEstadosAsync()).Single(e => e.Id == inicial.Id);
        dto.EsInicial = false;

        var resultado = await sut.GuardarEstadoAsync(dto);

        Assert.False(resultado.Exito);
        Assert.True((await sut.GetEstadosAsync()).Single(e => e.Id == inicial.Id).EsInicial);
    }

    /// <summary>EST-AUTO: los dos campos van juntos, o ninguno.</summary>
    [Fact]
    public async Task No_se_puede_configurar_dias_sin_estado_destino()
    {
        using var context = TestDbContextFactory.Create();
        var sut = new AdministracionService(context);
        var (inicial, _, _, _, _) = await Sembrar(context);

        var dto = (await sut.GetEstadosAsync()).Single(e => e.Id == inicial.Id);
        dto.DiasParaAutoTransicion = 5;
        dto.IdEstadoDestinoAutoTransicion = null;

        Assert.False((await sut.GuardarEstadoAsync(dto)).Exito);
    }

    [Fact]
    public async Task El_estado_destino_de_la_auto_transicion_no_puede_ser_el_mismo()
    {
        using var context = TestDbContextFactory.Create();
        var sut = new AdministracionService(context);
        var (inicial, _, _, _, _) = await Sembrar(context);

        var dto = (await sut.GetEstadosAsync()).Single(e => e.Id == inicial.Id);
        dto.DiasParaAutoTransicion = 5;
        dto.IdEstadoDestinoAutoTransicion = inicial.Id;

        Assert.False((await sut.GuardarEstadoAsync(dto)).Exito);
    }

    [Fact]
    public async Task Configurar_una_auto_transicion_valida()
    {
        using var context = TestDbContextFactory.Create();
        var sut = new AdministracionService(context);
        var (inicial, otro, _, _, _) = await Sembrar(context);

        var dto = (await sut.GetEstadosAsync()).Single(e => e.Id == inicial.Id);
        dto.DiasParaAutoTransicion = 5;
        dto.IdEstadoDestinoAutoTransicion = otro.Id;

        Assert.True((await sut.GuardarEstadoAsync(dto)).Exito);
        var guardado = (await sut.GetEstadosAsync()).Single(e => e.Id == inicial.Id);
        Assert.Equal(5, guardado.DiasParaAutoTransicion);
        Assert.Equal(otro.Id, guardado.IdEstadoDestinoAutoTransicion);
    }

    [Fact]
    public async Task Marcar_otro_como_inicial_le_saca_la_marca_al_anterior()
    {
        using var context = TestDbContextFactory.Create();
        var sut = new AdministracionService(context);
        var (inicial, otro, _, _, _) = await Sembrar(context);

        var dto = (await sut.GetEstadosAsync()).Single(e => e.Id == otro.Id);
        dto.EsInicial = true;
        await sut.GuardarEstadoAsync(dto);

        var estados = await sut.GetEstadosAsync();
        Assert.True(estados.Single(e => e.Id == otro.Id).EsInicial);
        Assert.False(estados.Single(e => e.Id == inicial.Id).EsInicial);
    }

    [Fact]
    public async Task No_se_elimina_un_estado_con_casos()
    {
        using var context = TestDbContextFactory.Create();
        var sut = new AdministracionService(context);
        var (_, otro, prioridad, usuario, entidad) = await Sembrar(context);
        context.Add(CasoEn(otro, prioridad, usuario, entidad));
        await context.SaveChangesAsync();

        var resultado = await sut.EliminarEstadoAsync(otro.Id);

        Assert.False(resultado.Exito);
        Assert.Contains("caso", resultado.Motivo!);
        Assert.Contains(await sut.GetEstadosAsync(), e => e.Id == otro.Id);
    }

    [Fact]
    public async Task No_se_elimina_el_unico_estado_inicial()
    {
        using var context = TestDbContextFactory.Create();
        var sut = new AdministracionService(context);
        var (inicial, _, _, _, _) = await Sembrar(context);

        var resultado = await sut.EliminarEstadoAsync(inicial.Id);

        Assert.False(resultado.Exito);
    }

    [Fact]
    public async Task No_se_elimina_una_prioridad_con_casos()
    {
        using var context = TestDbContextFactory.Create();
        var sut = new AdministracionService(context);
        var (inicial, _, prioridad, usuario, entidad) = await Sembrar(context);
        context.Add(CasoEn(inicial, prioridad, usuario, entidad));
        await context.SaveChangesAsync();

        Assert.False((await sut.EliminarPrioridadAsync(prioridad.Id)).Exito);
    }

    [Fact]
    public async Task No_se_elimina_un_grupo_con_criterios()
    {
        using var context = TestDbContextFactory.Create();
        var sut = new AdministracionService(context);
        var grupo = new Grupo { Nombre = "Salud" };
        context.Add(grupo);
        await context.SaveChangesAsync();
        await sut.GuardarCriterioAsync(new CriterioMaestroDto { IdGrupo = grupo.Id, Descripcion = "Controles atrasados" });

        Assert.False((await sut.EliminarGrupoAsync(grupo.Id)).Exito);
    }

    [Fact]
    public async Task Un_criterio_necesita_un_grupo_que_exista()
    {
        using var context = TestDbContextFactory.Create();
        var sut = new AdministracionService(context);

        var resultado = await sut.GuardarCriterioAsync(new CriterioMaestroDto { IdGrupo = 999, Descripcion = "Algo" });

        Assert.False(resultado.Exito);
        Assert.Empty(await sut.GetCriteriosAsync());
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task El_nombre_es_obligatorio_en_todos_los_maestros(string nombre)
    {
        using var context = TestDbContextFactory.Create();
        var sut = new AdministracionService(context);

        Assert.False((await sut.GuardarEstadoAsync(new EstadoMaestroDto { Nombre = nombre })).Exito);
        Assert.False((await sut.GuardarPrioridadAsync(new PrioridadMaestroDto { Nombre = nombre })).Exito);
        Assert.False((await sut.GuardarGrupoAsync(new GrupoMaestroDto { Nombre = nombre })).Exito);
    }

    [Fact]
    public async Task Los_listados_muestran_cuantas_cosas_dependen_de_cada_maestro()
    {
        using var context = TestDbContextFactory.Create();
        var sut = new AdministracionService(context);
        var (inicial, _, prioridad, usuario, entidad) = await Sembrar(context);
        context.Add(CasoEn(inicial, prioridad, usuario, entidad));
        await context.SaveChangesAsync();

        Assert.Equal(1, (await sut.GetEstadosAsync()).Single(e => e.Id == inicial.Id).CasosAsociados);
        Assert.Equal(1, (await sut.GetPrioridadesAsync()).Single(p => p.Id == prioridad.Id).CasosAsociados);
    }
}
