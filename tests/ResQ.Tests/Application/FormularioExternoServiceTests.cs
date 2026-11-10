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
            new Rol { Id = 1, Nombre = "Supervisor" },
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
        Comentarios = "Llega con lesiones.", MesaArticulacion = true,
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
        Assert.Equal(FormularioExterno.OrigenFormularioExterno, fila.Origen);
        Assert.Single(m.Context.FormularioExternoCriterio);
    }

    [Fact]
    public async Task Enviar_avisa_a_supervisores_pero_no_a_operadores()
    {
        var m = await Armar();

        await m.Sut.EnviarAsync(Pedido(m));

        var avisados = m.Context.Notificacion.Where(n => n.Tipo == NotificacionService.TipoCasoExterno)
            .Select(n => n.IdUsuario).ToList();
        Assert.Equal(new[] { m.Admin.Id, m.Supervisor.Id }.Order(), avisados.Order());
    }

    [Fact]
    public async Task Aceptar_crea_el_caso_con_la_prioridad_y_el_responsable_elegidos()
    {
        var m = await Armar();
        await m.Sut.EnviarAsync(Pedido(m));
        var externo = m.Context.FormularioExterno.Single();

        var resultado = await m.Sut.AceptarAsync(externo.Id, m.Supervisor.Id, m.Urgente.Id, m.Operador.Id);

        Assert.True(resultado.Exito);
        var caso = m.Context.Formulario.Single();
        Assert.Equal(resultado.IdFormulario, caso.Id);
        Assert.Equal(m.Inicial.Id, caso.IdEstado);
        Assert.Equal(m.Urgente.Id, caso.IdPrioridad);
        Assert.Equal(m.Operador.Id, caso.IdUsuarioResponsable);   // el elegido, no quien revisa
        Assert.Equal(externo.FechaEnvio, caso.FechaCarga);
        Assert.Equal(m.Criterio.Id, m.Context.FormularioCriterio.Single().IdCriterio);

        var actualizado = m.Context.FormularioExterno.Single();
        Assert.Equal(FormularioExterno.EstadoAceptado, actualizado.Estado);
        Assert.Equal(caso.Id, actualizado.IdFormularioCreado);
        Assert.Equal(m.Supervisor.Id, actualizado.IdUsuarioRevisor);
    }

    [Fact]
    public async Task Aceptar_sin_asignacion_deja_el_caso_sin_responsable()
    {
        var m = await Armar();
        await m.Sut.EnviarAsync(Pedido(m));
        var externo = m.Context.FormularioExterno.Single();

        var resultado = await m.Sut.AceptarAsync(externo.Id, m.Supervisor.Id, m.Urgente.Id, 0);

        Assert.True(resultado.Exito);
        Assert.Null(m.Context.Formulario.Single().IdUsuarioResponsable);
        Assert.Equal(m.Supervisor.Id, m.Context.Historial.Single().IdUsuario);   // el alta queda a nombre de quien revisa
    }

    [Fact]
    public async Task Aceptar_con_una_prioridad_o_un_responsable_inexistentes_no_crea_nada()
    {
        var m = await Armar();
        await m.Sut.EnviarAsync(Pedido(m));
        var id = m.Context.FormularioExterno.Single().Id;

        Assert.False((await m.Sut.AceptarAsync(id, m.Supervisor.Id, 999, m.Operador.Id)).Exito);
        Assert.False((await m.Sut.AceptarAsync(id, m.Supervisor.Id, m.Urgente.Id, 999)).Exito);

        Assert.Empty(m.Context.Formulario);
        Assert.Equal(FormularioExterno.EstadoPendiente, m.Context.FormularioExterno.Single().Estado);
    }

    [Fact]
    public async Task Aceptar_dos_veces_falla_y_no_duplica_el_caso()
    {
        var m = await Armar();
        await m.Sut.EnviarAsync(Pedido(m));
        var id = m.Context.FormularioExterno.Single().Id;
        await m.Sut.AceptarAsync(id, m.Supervisor.Id, m.Urgente.Id, m.Supervisor.Id);

        var segunda = await m.Sut.AceptarAsync(id, m.Admin.Id, m.Urgente.Id, m.Admin.Id);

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

    // ------------------------------------------------------------ importacion
    private static FormularioExternoDto PedidoImportado(Mundo m, string dni, params string[] avisos)
    {
        var pedido = Pedido(m);
        pedido.DNI = dni;
        pedido.FechaEnvio = new DateTime(2026, 10, 5, 19, 43, 28);
        pedido.Avisos = avisos.ToList();
        return pedido;
    }

    [Fact]
    public async Task Importar_carga_los_casos_como_pendientes_con_origen_fecha_y_avisos_cifrados()
    {
        var m = await Armar();

        var resultado = await m.Sut.ImportarAsync(new()
        {
            PedidoImportado(m, "11111112", "Criterio no reconocido: \"algo\""),
            PedidoImportado(m, "22222223")
        }, m.Admin.Id);

        Assert.True(resultado.Exito);
        var filas = m.Context.FormularioExterno.OrderBy(f => f.Id).ToList();
        Assert.Equal(2, filas.Count);
        Assert.All(filas, f =>
        {
            Assert.Equal(FormularioExterno.OrigenImportacion, f.Origen);
            Assert.Equal(FormularioExterno.EstadoPendiente, f.Estado);
            Assert.Equal(new DateTime(2026, 10, 5, 19, 43, 28), f.FechaEnvio);
        });
        Assert.StartsWith("ENC:", filas[0].Avisos);
        Assert.Null(filas[1].Avisos);
        Assert.Empty(m.Context.Formulario);
    }

    [Fact]
    public async Task Importar_avisa_una_sola_vez_a_cada_revisor_y_no_a_quien_importa()
    {
        var m = await Armar();

        await m.Sut.ImportarAsync(new()
        {
            PedidoImportado(m, "11111112"), PedidoImportado(m, "22222223"), PedidoImportado(m, "33333334")
        }, m.Admin.Id);

        var aviso = Assert.Single(m.Context.Notificacion);          // solo el supervisor: el admin es quien importo
        Assert.Equal(m.Supervisor.Id, aviso.IdUsuario);
        Assert.Contains("3 casos", aviso.Texto);
    }

    [Fact]
    public async Task GetPendientes_trae_origen_avisos_y_marca_los_dni_repetidos()
    {
        var m = await Armar();
        // Un caso real ya existente con el DNI 80569754 (el de Pedido).
        var enc = new EncryptionService(Clave);
        m.Context.Formulario.Add(new Formulario
        {
            NombreSolicitante = "s", MailSolicitante = "s", TelefonoSolicitante = "s", Altura = "1", CodigoPostal = "1",
            DNI = enc.Encrypt("80.569.754"), IdEstado = m.Inicial.Id, IdPrioridad = m.Urgente.Id,
            IdUsuarioResponsable = m.Admin.Id, EntidadId = m.Entidad.Id
        });
        await m.Context.SaveChangesAsync();

        // La importacion no carga DNI repetidos, asi que los repetidos llegan por el formulario publico.
        await m.Sut.ImportarAsync(new() { PedidoImportado(m, "11111112", "Entidad genérica") }, m.Admin.Id);
        var repetido = Pedido(m); repetido.DNI = "11111112";
        await m.Sut.EnviarAsync(repetido);
        var existente = Pedido(m); existente.DNI = "80569754";
        await m.Sut.EnviarAsync(existente);

        var pendientes = await m.Sut.GetPendientesAsync();

        Assert.Equal(FormularioExterno.OrigenImportacion, pendientes[0].Origen);
        Assert.Equal(new[] { "Entidad genérica" }, pendientes[0].Avisos);
        Assert.Null(pendientes[0].DniExistente);
        Assert.True(pendientes[0].DniRepetidoEnBandeja);
        Assert.True(pendientes[1].DniRepetidoEnBandeja);
        Assert.NotNull(pendientes[2].DniExistente);
        Assert.False(pendientes[2].DniRepetidoEnBandeja);
    }
}
