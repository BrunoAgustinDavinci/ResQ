using ResQ.Application.Services;
using ResQ.Domain.Entities;
using ResQ.Infrastructure.Data;

namespace ResQ.Tests.Application;

/// <summary>
/// SEG-01: tres contraseñas erradas seguidas bloquean la cuenta por un rato.
/// El bloqueo se levanta solo; no hace falta que intervenga un administrador.
/// </summary>
public class BloqueoCuentaTests
{
    private const string Mail = "laura@resq.org";

    private static async Task<UsuarioService> CrearSut(ResQDbContext context)
    {
        context.Usuario.Add(new Usuario
        {
            Nombre = "Laura", Apellido = "Fernández", Mail = Mail,
            Contraseña = BCrypt.Net.BCrypt.HashPassword("MiClave123"),
            FechaDeIngreso = DateTime.Now, IdRol = 1
        });
        await context.SaveChangesAsync();
        return new UsuarioService(context);
    }

    [Fact]
    public async Task Con_menos_de_tres_intentos_la_cuenta_sigue_abierta()
    {
        using var context = TestDbContextFactory.Create();
        var sut = await CrearSut(context);

        await sut.RegistrarIntentoFallidoAsync(Mail);
        await sut.RegistrarIntentoFallidoAsync(Mail);

        var (bloqueada, _) = await sut.EstadoBloqueoAsync(Mail);
        Assert.False(bloqueada);
    }

    [Fact]
    public async Task Al_tercer_intento_fallido_la_cuenta_queda_bloqueada()
    {
        using var context = TestDbContextFactory.Create();
        var sut = await CrearSut(context);

        for (var i = 0; i < UsuarioService.IntentosAntesDeBloquear; i++)
            await sut.RegistrarIntentoFallidoAsync(Mail);

        var (bloqueada, hasta) = await sut.EstadoBloqueoAsync(Mail);
        Assert.True(bloqueada);
        Assert.True(hasta > DateTime.Now);
    }

    [Fact]
    public async Task El_bloqueo_se_levanta_solo_cuando_vence()
    {
        using var context = TestDbContextFactory.Create();
        var sut = await CrearSut(context);
        for (var i = 0; i < UsuarioService.IntentosAntesDeBloquear; i++)
            await sut.RegistrarIntentoFallidoAsync(Mail);

        var usuario = context.Usuario.Single();
        usuario.BloqueadoHasta = DateTime.Now.AddMinutes(-1);   // ya vencido
        await context.SaveChangesAsync();

        var (bloqueada, _) = await sut.EstadoBloqueoAsync(Mail);
        Assert.False(bloqueada);
    }

    [Fact]
    public async Task Un_ingreso_correcto_reinicia_el_contador()
    {
        using var context = TestDbContextFactory.Create();
        var sut = await CrearSut(context);
        await sut.RegistrarIntentoFallidoAsync(Mail);
        await sut.RegistrarIntentoFallidoAsync(Mail);

        await sut.ReiniciarIntentosAsync(Mail);
        await sut.RegistrarIntentoFallidoAsync(Mail);

        var (bloqueada, _) = await sut.EstadoBloqueoAsync(Mail);
        Assert.False(bloqueada);   // arranco de cero: este es el primer fallo
    }

    [Fact]
    public async Task Un_mail_que_no_existe_no_rompe_ni_revela_nada()
    {
        using var context = TestDbContextFactory.Create();
        var sut = await CrearSut(context);

        await sut.RegistrarIntentoFallidoAsync("nadie@resq.org");

        var (bloqueada, hasta) = await sut.EstadoBloqueoAsync("nadie@resq.org");
        Assert.False(bloqueada);
        Assert.Null(hasta);
    }

    [Fact]
    public async Task Cambiar_la_contrasena_la_guarda_hasheada_y_destraba_la_cuenta()
    {
        using var context = TestDbContextFactory.Create();
        var sut = await CrearSut(context);
        for (var i = 0; i < UsuarioService.IntentosAntesDeBloquear; i++)
            await sut.RegistrarIntentoFallidoAsync(Mail);
        var id = context.Usuario.Single().Id;

        var resultado = await sut.CambiarContrasenaAsync(id, "OtraClave456");

        Assert.True(resultado.Exito);
        Assert.True(await sut.ValidateCredentialsAsync(Mail, "OtraClave456"));
        Assert.StartsWith("$2", context.Usuario.Single().Contraseña);   // hasheada, no texto plano
        var (bloqueada, _) = await sut.EstadoBloqueoAsync(Mail);
        Assert.False(bloqueada);
    }

    [Theory]
    [InlineData("")]
    [InlineData("corta")]
    public async Task No_acepta_una_contrasena_invalida(string nueva)
    {
        using var context = TestDbContextFactory.Create();
        var sut = await CrearSut(context);
        var id = context.Usuario.Single().Id;

        var resultado = await sut.CambiarContrasenaAsync(id, nueva);

        Assert.False(resultado.Exito);
        Assert.True(await sut.ValidateCredentialsAsync(Mail, "MiClave123"));   // sigue valiendo la vieja
    }
}
