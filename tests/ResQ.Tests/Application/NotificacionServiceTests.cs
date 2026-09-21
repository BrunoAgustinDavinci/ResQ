using ResQ.Application.DTOs;
using ResQ.Application.Services;
using ResQ.Domain.Entities;
using ResQ.Infrastructure.Data;

namespace ResQ.Tests.Application;

/// <summary>NOT-01: avisos en la app y por mail, con preferencias por usuario.</summary>
public class NotificacionServiceTests
{
    private static async Task<(int Ana, int Juan)> Sembrar(ResQDbContext context)
    {
        var ana = new Usuario { Nombre = "Ana", Apellido = "López", Mail = "ana@resq.org", Contraseña = "x", IdRol = 1 };
        var juan = new Usuario { Nombre = "Juan", Apellido = "Pérez", Mail = "juan@resq.org", Contraseña = "x", IdRol = 1 };
        context.AddRange(ana, juan);
        await context.SaveChangesAsync();
        return (ana.Id, juan.Id);
    }

    [Fact]
    public async Task Avisa_al_destinatario_cuando_la_accion_la_hizo_otra_persona()
    {
        using var context = TestDbContextFactory.Create();
        var sut = new NotificacionService(context);
        var (ana, juan) = await Sembrar(context);

        await sut.NotificarAsync(ana, juan, NotificacionService.TipoEstado, "Juan Pérez cambió el estado del caso #SIT-001", "/?searchTerm=1");

        var aviso = Assert.Single(await sut.GetUltimasAsync(ana));
        Assert.Contains("Juan Pérez", aviso.Texto);
        Assert.False(aviso.Leida);
        Assert.Equal(1, await sut.ContarNoLeidasAsync(ana));
    }

    [Fact]
    public async Task No_avisa_lo_que_hizo_uno_mismo()
    {
        using var context = TestDbContextFactory.Create();
        var sut = new NotificacionService(context);
        var (ana, _) = await Sembrar(context);

        await sut.NotificarAsync(ana, ana, NotificacionService.TipoEstado, "Ana cambió el estado");

        Assert.Empty(await sut.GetUltimasAsync(ana));
        Assert.Equal(0, await sut.ContarNoLeidasAsync(ana));
    }

    [Fact]
    public async Task El_sistema_puede_avisar_sin_actor()
    {
        using var context = TestDbContextFactory.Create();
        var sut = new NotificacionService(context);
        var (ana, _) = await Sembrar(context);

        await sut.NotificarAsync(ana, null, NotificacionService.TipoTurno, "Turno mañana a las 10:00");

        Assert.Single(await sut.GetUltimasAsync(ana));
    }

    [Fact]
    public async Task Con_los_avisos_en_la_app_apagados_no_aparecen_en_la_campanita_pero_el_mail_sale()
    {
        using var context = TestDbContextFactory.Create();
        var sut = new NotificacionService(context);
        var (ana, juan) = await Sembrar(context);
        await sut.GuardarPreferenciasAsync(ana, new PreferenciasNotificacionDto { PorMail = true, EnApp = false });

        await sut.NotificarAsync(ana, juan, NotificacionService.TipoAsignacion, "Te asignaron un caso");

        Assert.Empty(await sut.GetUltimasAsync(ana));
        Assert.Single(await sut.GetMailsPendientesAsync());
    }

    [Fact]
    public async Task Con_el_mail_apagado_no_queda_nada_pendiente_de_enviar()
    {
        using var context = TestDbContextFactory.Create();
        var sut = new NotificacionService(context);
        var (ana, juan) = await Sembrar(context);
        await sut.GuardarPreferenciasAsync(ana, new PreferenciasNotificacionDto { PorMail = false, EnApp = true });

        await sut.NotificarAsync(ana, juan, NotificacionService.TipoAsignacion, "Te asignaron un caso");

        Assert.Single(await sut.GetUltimasAsync(ana));
        Assert.Empty(await sut.GetMailsPendientesAsync());
    }

    [Fact]
    public async Task No_se_pueden_apagar_los_dos_medios_a_la_vez()
    {
        using var context = TestDbContextFactory.Create();
        var sut = new NotificacionService(context);
        var (ana, _) = await Sembrar(context);

        var resultado = await sut.GuardarPreferenciasAsync(ana, new PreferenciasNotificacionDto { PorMail = false, EnApp = false });

        Assert.False(resultado.Exito);
        var preferencias = await sut.GetPreferenciasAsync(ana);
        Assert.True(preferencias.PorMail);
        Assert.True(preferencias.EnApp);
    }

    [Fact]
    public async Task Solo_el_dueno_puede_marcar_su_notificacion_como_leida()
    {
        using var context = TestDbContextFactory.Create();
        var sut = new NotificacionService(context);
        var (ana, juan) = await Sembrar(context);
        await sut.NotificarAsync(ana, juan, NotificacionService.TipoEstado, "Algo pasó");
        var id = (await sut.GetUltimasAsync(ana)).Single().Id;

        await sut.MarcarLeidaAsync(id, juan);            // no es suya
        Assert.Equal(1, await sut.ContarNoLeidasAsync(ana));

        await sut.MarcarLeidaAsync(id, ana);
        Assert.Equal(0, await sut.ContarNoLeidasAsync(ana));
    }

    [Fact]
    public async Task Marcar_todas_leidas_deja_el_contador_en_cero()
    {
        using var context = TestDbContextFactory.Create();
        var sut = new NotificacionService(context);
        var (ana, juan) = await Sembrar(context);
        await sut.NotificarAsync(ana, juan, NotificacionService.TipoEstado, "Uno");
        await sut.NotificarAsync(ana, juan, NotificacionService.TipoComentario, "Dos");

        await sut.MarcarTodasLeidasAsync(ana);

        Assert.Equal(0, await sut.ContarNoLeidasAsync(ana));
    }

    [Fact]
    public async Task Un_mail_ya_enviado_no_vuelve_a_la_cola()
    {
        using var context = TestDbContextFactory.Create();
        var sut = new NotificacionService(context);
        var (ana, juan) = await Sembrar(context);
        await sut.NotificarAsync(ana, juan, NotificacionService.TipoAsignacion, "Te asignaron un caso");
        var pendiente = Assert.Single(await sut.GetMailsPendientesAsync());
        Assert.Equal("ana@resq.org", pendiente.Mail);

        await sut.MarcarMailEnviadoAsync(pendiente.Id);

        Assert.Empty(await sut.GetMailsPendientesAsync());
    }

    [Fact]
    public async Task Las_ultimas_vienen_de_la_mas_nueva_a_la_mas_vieja()
    {
        using var context = TestDbContextFactory.Create();
        var sut = new NotificacionService(context);
        var (ana, juan) = await Sembrar(context);
        await sut.NotificarAsync(ana, juan, NotificacionService.TipoEstado, "vieja");
        await sut.NotificarAsync(ana, juan, NotificacionService.TipoEstado, "nueva");

        var textos = (await sut.GetUltimasAsync(ana)).Select(n => n.Texto).ToList();

        Assert.Equal(new[] { "nueva", "vieja" }, textos);
    }
}
