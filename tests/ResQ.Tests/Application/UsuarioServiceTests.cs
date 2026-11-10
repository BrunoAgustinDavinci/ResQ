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

    [Fact]
    public async Task GetPaginadoAsync_devuelve_solo_la_pagina_pedida_y_el_total_completo()
    {
        using var context = TestDbContextFactory.Create();
        // El Rol tiene que existir: GetPaginadoAsync hace Include(u => u.Rol) y el
        // proveedor InMemory descarta las filas cuya FK requerida no resuelve.
        context.Rol.Add(new Rol { Id = 1, Nombre = "Operador" });
        for (var i = 1; i <= 25; i++)
        {
            context.Usuario.Add(new Usuario
            {
                Nombre = $"Usuario{i:D2}", Apellido = $"Apellido{i:D2}", Mail = $"u{i}@resq.org",
                Contraseña = "hash", FechaDeIngreso = DateTime.Now, IdRol = 1
            });
        }
        await context.SaveChangesAsync();
        var sut = new UsuarioService(context);

        var (primera, total) = await sut.GetPaginadoAsync(pagina: 1, tamanoPagina: 10);
        var (tercera, _) = await sut.GetPaginadoAsync(pagina: 3, tamanoPagina: 10);

        Assert.Equal(25, total);           // el total es de la tabla, no de la pagina
        Assert.Equal(10, primera.Count);
        Assert.Equal(5, tercera.Count);    // ultima pagina incompleta
        Assert.Equal("Apellido01", primera[0].Apellido);
        Assert.Equal("Apellido21", tercera[0].Apellido);
    }

    [Fact]
    public async Task GetPaginadoAsync_con_una_pagina_fuera_de_rango_devuelve_vacio_sin_romper()
    {
        using var context = TestDbContextFactory.Create();
        context.Rol.Add(new Rol { Id = 1, Nombre = "Operador" });
        context.Usuario.Add(new Usuario
        {
            Nombre = "Solo", Apellido = "Uno", Mail = "solo@resq.org",
            Contraseña = "hash", FechaDeIngreso = DateTime.Now, IdRol = 1
        });
        await context.SaveChangesAsync();
        var sut = new UsuarioService(context);

        // Control: la pagina 1 sí trae el usuario. Sin esto, el Empty de abajo
        // podria pasar por el gotcha del Include y no por la paginacion.
        var (pagina1, _) = await sut.GetPaginadoAsync(pagina: 1, tamanoPagina: 10);
        Assert.Single(pagina1);

        var (usuarios, total) = await sut.GetPaginadoAsync(pagina: 99, tamanoPagina: 10);

        Assert.Empty(usuarios);
        Assert.Equal(1, total);
    }

    [Fact]
    public async Task DeleteAsync_sin_actividad_registrada_elimina_al_usuario()
    {
        using var context = TestDbContextFactory.Create();
        var usuario = new Usuario
        {
            Nombre = "Sin", Apellido = "Actividad", Mail = "sinactividad@resq.org",
            Contraseña = "hash", FechaDeIngreso = DateTime.Now, IdRol = 1
        };
        context.Usuario.Add(usuario);
        await context.SaveChangesAsync();
        var sut = new UsuarioService(context);

        var (exito, motivo) = await sut.DeleteAsync(usuario.Id, usuario.Id);

        Assert.True(exito);
        Assert.Null(motivo);
        Assert.False(context.Usuario.Single().Activo);   // baja logica
    }

    [Fact]
    public async Task DeleteAsync_de_un_usuario_recien_creado_lo_elimina_junto_con_sus_codigos()
    {
        // Al crear un usuario se genera su codigo de verificacion: eso no es
        // actividad. Antes contaba como tal y un usuario sin tocar no se podia
        // borrar. Tampoco puede quedar la FK (Restrict) tirando un error 500.
        using var context = TestDbContextFactory.Create();
        var usuario = new Usuario
        {
            Nombre = "Con", Apellido = "Token", Mail = "contoken@resq.org",
            Contraseña = "hash", FechaDeIngreso = DateTime.Now, IdRol = 1
        };
        context.Usuario.Add(usuario);
        await context.SaveChangesAsync();
        context.TokenAutenticacion.Add(new TokenAutenticacion
        {
            IdUsuario = usuario.Id, Token = "123456", TipoToken = "Verificacion",
            FechaGeneracion = DateTime.Now, FechaExpiracion = DateTime.Now.AddHours(24), EsValido = true
        });
        await context.SaveChangesAsync();
        var sut = new UsuarioService(context);

        var (exito, motivo) = await sut.DeleteAsync(usuario.Id, usuario.Id);

        Assert.True(exito);
        Assert.Null(motivo);
        Assert.False(context.Usuario.Single().Activo);
        Assert.Empty(context.TokenAutenticacion);
    }

    [Fact]
    public async Task DeleteAsync_con_formulario_asignado_lo_deja_sin_asignar()
    {
        using var context = TestDbContextFactory.Create();
        var usuario = new Usuario
        {
            Nombre = "Con", Apellido = "Casos", Mail = "concasos@resq.org",
            Contraseña = "hash", FechaDeIngreso = DateTime.Now, IdRol = 1
        };
        context.Usuario.Add(usuario);
        await context.SaveChangesAsync();
        context.Formulario.Add(new Formulario
        {
            NombreSolicitante = "X", MailSolicitante = "x@x.com", TelefonoSolicitante = "123",
            Altura = "1", CodigoPostal = "1000", IdEstado = 1, IdUsuarioResponsable = usuario.Id, IdPrioridad = 1
        });
        await context.SaveChangesAsync();
        var sut = new UsuarioService(context);

        var (exito, motivo) = await sut.DeleteAsync(usuario.Id, usuario.Id);

        Assert.True(exito);
        Assert.False(context.Usuario.Single().Activo);
        Assert.Null(context.Formulario.Single().IdUsuarioResponsable);
    }
}
