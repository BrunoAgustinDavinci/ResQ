using ResQ.Application.DTOs;
using ResQ.Application.Services;
using ResQ.Domain.Entities;
using ResQ.Infrastructure.Data;

namespace ResQ.Tests.Application;

/// <summary>CAL-01: turnos como recordatorio interno del caso.</summary>
public class TurnoServiceTests
{
    private static TurnoService CrearSut(ResQDbContext context) =>
        new(context, new EncryptionService("clave-de-prueba-para-los-tests-32b"));

    private static async Task<(int CasoDeAna, int CasoDeJuan, int Ana, int Juan)> Sembrar(ResQDbContext context)
    {
        var ana = new Usuario { Nombre = "Ana", Apellido = "López", Mail = "a@resq.org", Contraseña = "x", IdRol = 1 };
        var juan = new Usuario { Nombre = "Juan", Apellido = "Pérez", Mail = "j@resq.org", Contraseña = "x", IdRol = 1 };
        context.AddRange(ana, juan);
        await context.SaveChangesAsync();

        var deAna = new Formulario { NombreSolicitante = "s", MailSolicitante = "s", TelefonoSolicitante = "s", Altura = "1", CodigoPostal = "1", IdUsuarioResponsable = ana.Id };
        var deJuan = new Formulario { NombreSolicitante = "s", MailSolicitante = "s", TelefonoSolicitante = "s", Altura = "1", CodigoPostal = "1", IdUsuarioResponsable = juan.Id };
        context.AddRange(deAna, deJuan);
        await context.SaveChangesAsync();
        return (deAna.Id, deJuan.Id, ana.Id, juan.Id);
    }

    private static TurnoDto Turno(int casoId, DateTime cuando) => new()
    {
        IdFormulario = casoId, Tipo = "Médico", FechaHora = cuando, Lugar = "Hospital Municipal", Estado = "Pendiente"
    };

    [Fact]
    public async Task Alta_y_listado_por_caso()
    {
        using var context = TestDbContextFactory.Create();
        var sut = CrearSut(context);
        var (caso, _, ana, _) = await Sembrar(context);

        var resultado = await sut.GuardarAsync(Turno(caso, DateTime.Today.AddDays(3).AddHours(10)), ana);

        Assert.True(resultado.Exito);
        var turno = Assert.Single(await sut.GetPorFormularioAsync(caso));
        Assert.Equal("Médico", turno.Tipo);
        Assert.Equal("Ana López", turno.Autor);
        Assert.Equal("Pendiente", turno.Estado);
    }

    [Fact]
    public async Task Los_turnos_se_listan_del_mas_proximo_al_mas_lejano()
    {
        using var context = TestDbContextFactory.Create();
        var sut = CrearSut(context);
        var (caso, _, ana, _) = await Sembrar(context);

        await sut.GuardarAsync(Turno(caso, DateTime.Today.AddDays(10)), ana);
        await sut.GuardarAsync(Turno(caso, DateTime.Today.AddDays(2)), ana);

        var fechas = (await sut.GetPorFormularioAsync(caso)).Select(t => t.FechaHora).ToList();
        Assert.True(fechas[0] < fechas[1]);
    }

    [Theory]
    [InlineData("Quiropráctico")]
    [InlineData("")]
    public async Task Rechaza_un_tipo_que_no_esta_en_la_lista(string tipo)
    {
        using var context = TestDbContextFactory.Create();
        var sut = CrearSut(context);
        var (caso, _, ana, _) = await Sembrar(context);

        var dto = Turno(caso, DateTime.Today.AddDays(1));
        dto.Tipo = tipo;

        Assert.False((await sut.GuardarAsync(dto, ana)).Exito);
        Assert.Empty(await sut.GetPorFormularioAsync(caso));
    }

    [Fact]
    public async Task Rechaza_un_turno_sin_fecha()
    {
        using var context = TestDbContextFactory.Create();
        var sut = CrearSut(context);
        var (caso, _, ana, _) = await Sembrar(context);

        var dto = Turno(caso, default);

        Assert.False((await sut.GuardarAsync(dto, ana)).Exito);
    }

    [Fact]
    public async Task La_agenda_trae_solo_los_casos_a_cargo_del_usuario()
    {
        using var context = TestDbContextFactory.Create();
        var sut = CrearSut(context);
        var (casoDeAna, casoDeJuan, ana, juan) = await Sembrar(context);
        await sut.GuardarAsync(Turno(casoDeAna, DateTime.Today.AddDays(1).AddHours(9)), ana);
        await sut.GuardarAsync(Turno(casoDeJuan, DateTime.Today.AddDays(1).AddHours(11)), juan);

        var agenda = await sut.GetAgendaAsync(ana, DateTime.Today, DateTime.Today.AddDays(30));

        var turno = Assert.Single(agenda);
        Assert.Equal(casoDeAna, turno.IdFormulario);
    }

    [Fact]
    public async Task La_agenda_respeta_el_rango_de_fechas()
    {
        using var context = TestDbContextFactory.Create();
        var sut = CrearSut(context);
        var (caso, _, ana, _) = await Sembrar(context);
        await sut.GuardarAsync(Turno(caso, DateTime.Today.AddDays(40)), ana);

        Assert.Empty(await sut.GetAgendaAsync(ana, DateTime.Today, DateTime.Today.AddDays(30)));
    }

    [Fact]
    public async Task Los_pendientes_de_recordatorio_son_los_proximos_sin_aviso_y_sin_cerrar()
    {
        using var context = TestDbContextFactory.Create();
        var sut = CrearSut(context);
        var (caso, _, ana, _) = await Sembrar(context);
        await sut.GuardarAsync(Turno(caso, DateTime.Now.AddHours(5)), ana);          // entra
        await sut.GuardarAsync(Turno(caso, DateTime.Now.AddDays(10)), ana);          // fuera de la ventana
        var cancelado = Turno(caso, DateTime.Now.AddHours(6));
        cancelado.Estado = "Cancelado";
        await sut.GuardarAsync(cancelado, ana);                                       // cancelado: no se avisa

        var pendientes = await sut.GetPendientesDeRecordatorioAsync(DateTime.Now.AddHours(48));

        var turno = Assert.Single(pendientes);
        Assert.Equal("Pendiente", turno.Estado);
    }

    [Fact]
    public async Task Un_turno_ya_avisado_no_se_vuelve_a_avisar()
    {
        using var context = TestDbContextFactory.Create();
        var sut = CrearSut(context);
        var (caso, _, ana, _) = await Sembrar(context);
        await sut.GuardarAsync(Turno(caso, DateTime.Now.AddHours(5)), ana);
        var turnoId = (await sut.GetPorFormularioAsync(caso)).Single().Id;

        await sut.MarcarRecordatorioEnviadoAsync(turnoId);

        Assert.Empty(await sut.GetPendientesDeRecordatorioAsync(DateTime.Now.AddHours(48)));
    }

    [Fact]
    public async Task Reprogramar_el_turno_vuelve_a_habilitar_el_recordatorio()
    {
        using var context = TestDbContextFactory.Create();
        var sut = CrearSut(context);
        var (caso, _, ana, _) = await Sembrar(context);
        await sut.GuardarAsync(Turno(caso, DateTime.Now.AddHours(5)), ana);
        var turno = (await sut.GetPorFormularioAsync(caso)).Single();
        await sut.MarcarRecordatorioEnviadoAsync(turno.Id);

        turno.FechaHora = DateTime.Now.AddHours(20);
        await sut.GuardarAsync(turno, ana);

        Assert.Single(await sut.GetPendientesDeRecordatorioAsync(DateTime.Now.AddHours(48)));
    }

    [Fact]
    public async Task Eliminar_saca_el_turno_y_dice_cual_era()
    {
        using var context = TestDbContextFactory.Create();
        var sut = CrearSut(context);
        var (caso, _, ana, _) = await Sembrar(context);
        await sut.GuardarAsync(Turno(caso, DateTime.Today.AddDays(2).AddHours(15)), ana);
        var turnoId = (await sut.GetPorFormularioAsync(caso)).Single().Id;

        var resultado = await sut.EliminarAsync(turnoId);

        Assert.True(resultado.Exito);
        Assert.Contains("Médico", resultado.Descripcion!);
        Assert.Equal(caso, resultado.IdFormulario);
        Assert.Empty(await sut.GetPorFormularioAsync(caso));
    }
}
