using ResQ.Application.DTOs;
using ResQ.Application.Services;
using ResQ.Domain.Entities;

namespace ResQ.Tests.Application;

public class UsuarioServiceTests
{
    [Fact]
    public async Task ValidateCredentialsAsync_con_hash_BCrypt_y_contraseña_correcta_devuelve_true()
    {
        using var context = TestDbContextFactory.Create();
        context.Usuario.Add(new Usuario
        {
            Nombre = "Laura",
            Apellido = "Fernández",
            Mail = "laura@resq.org",
            Contraseña = BCrypt.Net.BCrypt.HashPassword("MiClave123"),
            FechaDeIngreso = DateTime.Now,
            IdRol = 1
        });
        await context.SaveChangesAsync();
        var sut = new UsuarioService(context);

        var resultado = await sut.ValidateCredentialsAsync("laura@resq.org", "MiClave123");

        Assert.True(resultado);
    }

    [Fact]
    public async Task ValidateCredentialsAsync_con_hash_BCrypt_y_contraseña_incorrecta_devuelve_false()
    {
        using var context = TestDbContextFactory.Create();
        context.Usuario.Add(new Usuario
        {
            Nombre = "Laura",
            Apellido = "Fernández",
            Mail = "laura@resq.org",
            Contraseña = BCrypt.Net.BCrypt.HashPassword("MiClave123"),
            FechaDeIngreso = DateTime.Now,
            IdRol = 1
        });
        await context.SaveChangesAsync();
        var sut = new UsuarioService(context);

        var resultado = await sut.ValidateCredentialsAsync("laura@resq.org", "ClaveIncorrecta");

        Assert.False(resultado);
    }

    [Fact]
    public async Task ValidateCredentialsAsync_con_contraseña_en_texto_plano_devuelve_true()
    {
        // Cubre el dato semilla existente (Inserts.sql), guardado sin hashear,
        // que ValidateCredentialsAsync soporta por compatibilidad hacia atras.
        using var context = TestDbContextFactory.Create();
        context.Usuario.Add(new Usuario
        {
            Nombre = "Juan",
            Apellido = "Pérez",
            Mail = "juan@resq.org",
            Contraseña = "texto_plano_legado",
            FechaDeIngreso = DateTime.Now,
            IdRol = 3
        });
        await context.SaveChangesAsync();
        var sut = new UsuarioService(context);

        var resultado = await sut.ValidateCredentialsAsync("juan@resq.org", "texto_plano_legado");

        Assert.True(resultado);
    }

    [Fact]
    public async Task ValidateCredentialsAsync_con_texto_plano_y_contraseña_incorrecta_devuelve_false()
    {
        using var context = TestDbContextFactory.Create();
        context.Usuario.Add(new Usuario
        {
            Nombre = "Juan",
            Apellido = "Pérez",
            Mail = "juan@resq.org",
            Contraseña = "texto_plano_legado",
            FechaDeIngreso = DateTime.Now,
            IdRol = 3
        });
        await context.SaveChangesAsync();
        var sut = new UsuarioService(context);

        var resultado = await sut.ValidateCredentialsAsync("juan@resq.org", "otra_cosa");

        Assert.False(resultado);
    }

    [Fact]
    public async Task ValidateCredentialsAsync_con_email_inexistente_devuelve_false()
    {
        using var context = TestDbContextFactory.Create();
        var sut = new UsuarioService(context);

        var resultado = await sut.ValidateCredentialsAsync("nadie@resq.org", "cualquiera");

        Assert.False(resultado);
    }

    [Fact]
    public async Task CreateAsync_guarda_la_contraseña_hasheada_con_BCrypt_no_en_texto_plano()
    {
        using var context = TestDbContextFactory.Create();
        context.Rol.Add(new Rol { Id = 1, Nombre = "Administrador" });
        await context.SaveChangesAsync();
        var sut = new UsuarioService(context);

        await sut.CreateAsync(new UsuarioDto
        {
            Nombre = "Nueva",
            Apellido = "Usuaria",
            Mail = "nueva@resq.org",
            IdRol = 1
        }, "ContraseñaEnClaro");

        var guardado = context.Usuario.Single(u => u.Mail == "nueva@resq.org");
        Assert.StartsWith("$2", guardado.Contraseña);
        Assert.NotEqual("ContraseñaEnClaro", guardado.Contraseña);
    }
}
