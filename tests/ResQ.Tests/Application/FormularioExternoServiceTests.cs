using Microsoft.Extensions.Logging.Abstractions;
using ResQ.Application.DTOs;
using ResQ.Application.Services;
using ResQ.Domain.Entities;
using ResQ.Infrastructure.Data;
using ResQ.Tests.Web;

namespace ResQ.Tests.Application;

/// <summary>FORM-EXT: casos externos pendientes, aceptar y rechazar.</summary>
public class FormularioExternoServiceTests
{
    private const string Clave = "clave-de-prueba-para-los-tests-32b";

    private sealed record Mundo(
        ResQDbContext Context, FormularioExternoService Sut, Usuario Admin, Usuario Supervisor,
        Usuario Operador, Estado Inicial, Prioridad Urgente, Entidad Entidad, Criterio Criterio);

    private static async Task<Mundo> Armar()
    {
        var context = TestDbContextFactory.Create();
        context.Rol.AddRange(
            new Rol { Id = 1, Nombre = "Administrador" },
            new Rol { Id = 2, Nombre = "Supervisor" },
            new Rol { Id = 3, Nombre = "Operador" });

        Usuario U(string nombre, int rol) => new()
        {
            Nombre = nombre, Apellido = "X", Mail = $"{nombre}@resq.org", Contraseña = "x", IdRol = rol
        };
        var admin = U("admin", 1);
        var supervisor = U("super", 2);
        var operador = U("oper", 3);
        var inicial = new Estado { Nombre = "Sin asignar", EsInicial = true };
        var urgente = new Prioridad { Nombre = "Crítico", Descripcion = "c", Orden = 1 };
        var baja = new Prioridad { Nombre = "Bajo", Descripcion = "b", Orden = 3 };
        var entidad = new Entidad { Nombre = "Escuela Primaria N° 5" };
        var grupo = new Grupo { Nombre = "Salud" };
        context.AddRange(admin, supervisor, operador, inicial, baja, urgente, entidad, grupo);
        await context.SaveChangesAsync();

        var criterio = new Criterio { IdGrupo = grupo.Id, Descripcion = "SIN PROBLEMAS DE SALUD." };
        context.Criterio.Add(criterio);
        await context.SaveChangesAsync();

        var enc = new EncryptionService(Clave);
        var sut = new FormularioExternoService(
            context, enc,
            new FormularioService(context, enc, new FakeGeocodificacionService()),
            new NotificacionService(context),
            new EmailService(new SmtpSettings()),   // sin host: el envio falla rapido y se loguea
            NullLogger<FormularioExternoService>.Instance);

        return new Mundo(context, sut, admin, supervisor, operador, inicial, urgente, entidad, criterio);
    }

    private static FormularioExternoDto Pedido(Mundo m) => new()
    {
        NombreSolicitante = "Alberto Martinez", MailSolicitante = "a@b.com", TelefonoSolicitante = "1130221838",
        NombreMenor = "Mario Gutierrez", DNI = "80569754", FechaNacimiento = new DateTime(2020, 7, 20), Edad = 6,
        Calle = "Dr Angel Gallardo", Altura = "842", CodigoPostal = "1663",
        Comentarios = "Llega con lesiones.", MesaArticulacion = "A definir",
        EntidadId = m.Entidad.Id, Criterios = new() { m.Criterio.Id }
    };

    [Fact]
    public async Task Enviar_guarda_pendiente_cifrado_y_con_criterios()
    {
        var m = await Armar();

        var resultado = await m.Sut.EnviarAsync(Pedido(m));

        Assert.True(resultado.Exito);
        var fila = m.Context.FormularioExterno.Single();
        Assert.Equal(FormularioExterno.EstadoPendiente, fila.Estado);
        Assert.StartsWith("ENC:", fila.DNI);
        Assert.StartsWith("ENC:", fila.MailSolicitante);
        Assert.StartsWith("ENC:", fila.Comentarios);
        Assert.Single(m.Context.FormularioExternoCriterio);
    }

    [Fact]
    public async Task Enviar_avisa_a_supervisores_y_administradores_pero_no_a_operadores()
    {
        var m = await Armar();

        await m.Sut.EnviarAsync(Pedido(m));

        var avisados = m.Context.Notificacion.Where(n => n.Tipo == NotificacionService.TipoCasoExterno)
            .Select(n => n.IdUsuario).ToList();
        Assert.Equal(new[] { m.Admin.Id, m.Supervisor.Id }.Order(), avisados.Order());
    }

    [Fact]
    public async Task Aceptar_crea_el_caso_con_estado_inicial_prioridad_mas_urgente_y_responsable()
    {
        var m = await Armar();
        await m.Sut.EnviarAsync(Pedido(m));
        var externo = m.Context.FormularioExterno.Single();

        var resultado = await m.Sut.AceptarAsync(externo.Id, m.Supervisor.Id);

        Assert.True(resultado.Exito);
        var caso = m.Context.Formulario.Single();
        Assert.Equal(resultado.IdFormulario, caso.Id);
        Assert.Equal(m.Inicial.Id, caso.IdEstado);
        Assert.Equal(m.Urgente.Id, caso.IdPrioridad);
        Assert.Equal(m.Supervisor.Id, caso.IdUsuarioResponsable);
        Assert.Equal(externo.FechaEnvio, caso.FechaCarga);
        Assert.Equal(m.Criterio.Id, m.Context.FormularioCriterio.Single().IdCriterio);

        var actualizado = m.Context.FormularioExterno.Single();
        Assert.Equal(FormularioExterno.EstadoAceptado, actualizado.Estado);
        Assert.Equal(caso.Id, actualizado.IdFormularioCreado);
        Assert.Equal(m.Supervisor.Id, actualizado.IdUsuarioRevisor);
    }

    [Fact]
    public async Task Aceptar_dos_veces_falla_y_no_duplica_el_caso()
    {
        var m = await Armar();
        await m.Sut.EnviarAsync(Pedido(m));
        var id = m.Context.FormularioExterno.Single().Id;
        await m.Sut.AceptarAsync(id, m.Supervisor.Id);

        var segunda = await m.Sut.AceptarAsync(id, m.Admin.Id);

        Assert.False(segunda.Exito);
        Assert.Single(m.Context.Formulario);
    }

    [Fact]
    public async Task Rechazar_sin_motivo_no_cambia_nada()
    {
        var m = await Armar();
        await m.Sut.EnviarAsync(Pedido(m));
        var id = m.Context.FormularioExterno.Single().Id;

        var resultado = await m.Sut.RechazarAsync(id, m.Supervisor.Id, "   ");

        Assert.False(resultado.Exito);
        Assert.Equal(FormularioExterno.EstadoPendiente, m.Context.FormularioExterno.Single().Estado);
    }

    [Fact]
    public async Task Rechazar_con_motivo_guarda_el_motivo_y_no_crea_el_caso()
    {
        var m = await Armar();
        await m.Sut.EnviarAsync(Pedido(m));
        var id = m.Context.FormularioExterno.Single().Id;

        var resultado = await m.Sut.RechazarAsync(id, m.Supervisor.Id, "Falta información de contacto");

        Assert.True(resultado.Exito);
        var fila = m.Context.FormularioExterno.Single();
        Assert.Equal(FormularioExterno.EstadoRechazado, fila.Estado);
        Assert.Equal("Falta información de contacto", fila.MotivoRechazo);
        Assert.Equal(m.Supervisor.Id, fila.IdUsuarioRevisor);
        Assert.Empty(m.Context.Formulario);
    }

    [Fact]
    public async Task Un_motivo_demasiado_largo_se_rechaza()
    {
        var m = await Armar();
        await m.Sut.EnviarAsync(Pedido(m));
        var id = m.Context.FormularioExterno.Single().Id;

        var resultado = await m.Sut.RechazarAsync(id, m.Supervisor.Id, new string('a', 501));

        Assert.False(resultado.Exito);
    }

    [Fact]
    public async Task GetPendientes_solo_trae_los_pendientes_ya_descifrados()
    {
        var m = await Armar();
        await m.Sut.EnviarAsync(Pedido(m));
        await m.Sut.EnviarAsync(Pedido(m));
        var aRechazar = m.Context.FormularioExterno.OrderBy(f => f.Id).First().Id;
        await m.Sut.RechazarAsync(aRechazar, m.Supervisor.Id, "Duplicado");

        var pendientes = await m.Sut.GetPendientesAsync();

        var caso = Assert.Single(pendientes);
        Assert.Equal("80569754", caso.DNI);
        Assert.Equal("Alberto Martinez", caso.NombreSolicitante);
        Assert.Equal("Escuela Primaria N° 5", caso.NombreEntidad);
        Assert.Equal(new[] { "SIN PROBLEMAS DE SALUD." }, caso.CriteriosTexto);
    }
}
