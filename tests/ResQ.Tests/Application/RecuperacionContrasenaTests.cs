using ResQ.Application.Services;
using ResQ.Domain.Entities;
using ResQ.Infrastructure.Data;

namespace ResQ.Tests.Application;

/// <summary>SEG-02: código por mail para restablecer la contraseña.</summary>
public class RecuperacionContrasenaTests
{
    private static async Task<int> SembrarUsuario(ResQDbContext context)
    {
        var usuario = new Usuario
        {
            Nombre = "Laura", Apellido = "Fernández", Mail = "laura@resq.org",
            Contraseña = "hash", FechaDeIngreso = DateTime.Now, IdRol = 1
        };
        context.Usuario.Add(usuario);
        await context.SaveChangesAsync();
        return usuario.Id;
    }

    [Fact]
    public async Task El_codigo_de_recuperacion_sirve_una_sola_vez()
    {
        using var context = TestDbContextFactory.Create();
        var sut = new TokenAutenticacionService(context, new EncryptionService("clave-de-prueba-para-los-tests-32b"));
        var id = await SembrarUsuario(context);

        var codigo = await sut.GenerarCodigoRecuperacionAsync(id);

        Assert.True(await sut.ConsumirCodigoRecuperacionAsync(id, codigo));
        Assert.False(await sut.ConsumirCodigoRecuperacionAsync(id, codigo));
    }

    [Fact]
    public async Task Un_codigo_de_otro_tipo_no_sirve_para_recuperar()
    {
        // Si el codigo de MFA sirviera para cambiar la contraseña, cualquier
        // codigo interceptado alcanzaria para tomar la cuenta.
        using var context = TestDbContextFactory.Create();
        var sut = new TokenAutenticacionService(context, new EncryptionService("clave-de-prueba-para-los-tests-32b"));
        var id = await SembrarUsuario(context);

        var codigoMfa = await sut.GenerarCodigoMfaAsync(id);

        Assert.False(await sut.ConsumirCodigoRecuperacionAsync(id, codigoMfa));
    }

    [Fact]
    public async Task Un_codigo_vencido_no_sirve()
    {
        using var context = TestDbContextFactory.Create();
        var sut = new TokenAutenticacionService(context, new EncryptionService("clave-de-prueba-para-los-tests-32b"));
        var id = await SembrarUsuario(context);
        var codigo = await sut.GenerarCodigoRecuperacionAsync(id);

        var token = context.TokenAutenticacion.Single();
        token.FechaExpiracion = DateTime.Now.AddMinutes(-1);
        await context.SaveChangesAsync();

        Assert.False(await sut.ConsumirCodigoRecuperacionAsync(id, codigo));
    }
}
