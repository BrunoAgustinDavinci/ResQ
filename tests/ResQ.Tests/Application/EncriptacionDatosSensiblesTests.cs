using System.Text;
using ResQ.Application.DTOs;
using ResQ.Application.Services;
using ResQ.Domain.Entities;
using ResQ.Infrastructure.Data;

namespace ResQ.Tests.Application;

/// <summary>
/// SEG-06: los datos sensibles que quedaban en claro (comentarios del caso,
/// nota de turnos, historial de comentarios y adjuntos en disco) se guardan
/// cifrados, y lo ya cargado en claro se cifra al arrancar la app.
/// </summary>
public class EncriptacionDatosSensiblesTests : IDisposable
{
    private readonly EncryptionService _enc = new("clave-de-prueba-para-los-tests-32b");
    private readonly string _raiz = Path.Combine(Path.GetTempPath(), "resq-enc-" + Guid.NewGuid());

    public void Dispose()
    {
        if (Directory.Exists(_raiz)) Directory.Delete(_raiz, recursive: true);
    }

    // ------------------------------------------------------------ bytes
    [Fact]
    public void Los_bytes_cifrados_vuelven_a_los_originales()
    {
        var original = Encoding.UTF8.GetBytes("contenido de un informe");

        var cifrado = _enc.EncryptBytes(original);

        Assert.NotEqual(original, cifrado);
        Assert.Equal(original, _enc.DecryptBytes(cifrado));
    }

    [Fact]
    public void Un_archivo_viejo_sin_cifrar_se_lee_tal_cual()
    {
        var legado = Encoding.UTF8.GetBytes("archivo subido antes del cambio");

        Assert.Equal(legado, _enc.DecryptBytes(legado));
    }

    [Fact]
    public void Cifrar_dos_veces_no_lo_cifra_de_nuevo()
    {
        var cifrado = _enc.EncryptBytes(Encoding.UTF8.GetBytes("x"));

        Assert.Equal(cifrado, _enc.EncryptBytes(cifrado));
    }

    // ------------------------------------------------------ formulario
    private async Task<FormularioDto> SembrarCaso(ResQDbContext context)
    {
        var estado = new Estado { Nombre = "Sin Asignación", EsInicial = true };
        var prioridad = new Prioridad { Nombre = "Alto", Descripcion = "x" };
        var usuario = new Usuario { Nombre = "Ana", Apellido = "López", Mail = "a@resq.org", Contraseña = "x", IdRol = 1 };
        var entidad = new Entidad { Nombre = "Escuela" };
        context.AddRange(estado, prioridad, usuario, entidad);
        await context.SaveChangesAsync();

        return await new FormularioService(context, _enc, new ResQ.Tests.Web.FakeGeocodificacionService()).CreateAsync(new FormularioDto
        {
            NombreSolicitante = "s", MailSolicitante = "s@s.com", TelefonoSolicitante = "1",
            NombreMenor = "Sofía", DNI = "45123678", Altura = "1", CodigoPostal = "1704",
            Comentarios = "Vive con la abuela, la madre está detenida.",
            IdEstado = estado.Id, IdPrioridad = prioridad.Id, IdUsuarioResponsable = usuario.Id, EntidadId = entidad.Id
        });
    }

    [Fact]
    public async Task Los_comentarios_del_caso_se_guardan_cifrados_y_se_leen_legibles()
    {
        using var context = TestDbContextFactory.Create();
        var caso = await SembrarCaso(context);

        Assert.StartsWith("ENC:", context.Formulario.Single().Comentarios);
        Assert.Equal("Vive con la abuela, la madre está detenida.", caso.Comentarios);
    }

    [Fact]
    public async Task Editar_los_comentarios_no_deja_el_texto_en_el_historial()
    {
        using var context = TestDbContextFactory.Create();
        var caso = await SembrarCaso(context);

        caso.Comentarios = "Se mudaron con un tío.";
        await new FormularioService(context, _enc, new ResQ.Tests.Web.FakeGeocodificacionService()).UpdateAsync(caso, usuarioActualId: 1);

        var detalle = context.HistorialDetalle.Single(d => d.CampoModificado == "Comentarios");
        Assert.DoesNotContain("abuela", detalle.ValorAnterior ?? "");
        Assert.DoesNotContain("tío", detalle.ValorNuevo ?? "");
    }

    // ----------------------------------------------------------- turnos
    [Fact]
    public async Task La_nota_del_turno_se_guarda_cifrada()
    {
        using var context = TestDbContextFactory.Create();
        var caso = await SembrarCaso(context);
        var turnos = new TurnoService(context, _enc);

        await turnos.GuardarAsync(new TurnoDto
        {
            IdFormulario = caso.Id, Tipo = "Psicológico", FechaHora = DateTime.Now.AddDays(1),
            Estado = "Pendiente", Nota = "Hablar del episodio en la escuela"
        }, usuarioId: caso.IdUsuarioResponsable!.Value);

        Assert.StartsWith("ENC:", context.Turno.Single().Nota);
        Assert.Equal("Hablar del episodio en la escuela", (await turnos.GetPorFormularioAsync(caso.Id)).Single().Nota);
    }

    // ---------------------------------------------------------- adjuntos
    [Fact]
    public async Task El_adjunto_en_disco_esta_cifrado_y_se_descarga_original()
    {
        using var context = TestDbContextFactory.Create();
        var caso = await SembrarCaso(context);
        var sut = new AdjuntoService(context, _raiz, _enc);
        var contenido = Encoding.UTF8.GetBytes("informe psicologico confidencial");

        await sut.GuardarAsync(caso.Id, "informe.pdf", contenido.Length, new MemoryStream(contenido));

        var enDisco = await File.ReadAllBytesAsync(Directory.GetFiles(_raiz, "*.pdf", SearchOption.AllDirectories).Single());
        Assert.DoesNotContain("confidencial", Encoding.UTF8.GetString(enDisco));

        var descargado = await sut.ObtenerArchivoAsync(context.Adjunto.Single().Id);
        Assert.Equal(contenido, descargado!.Value.Contenido);
    }

    // ------------------------------------------------ datos ya cargados
    [Fact]
    public async Task Al_arrancar_se_cifra_lo_que_estaba_en_claro_y_una_segunda_pasada_no_cambia_nada()
    {
        using var context = TestDbContextFactory.Create();
        var caso = await SembrarCaso(context);

        // Simula los datos semilla: cargados directo en la base, sin cifrar.
        var fila = context.Formulario.Single();
        fila.NombreMenor = "Mateo Fernández";
        fila.DNI = "46234567";
        fila.Comentarios = "Familia en situación de calle.";
        context.Comentario.Add(new Comentario { IdFormulario = fila.Id, IdUsuario = caso.IdUsuarioResponsable!.Value, Texto = "Visita hecha", FechaCreacion = DateTime.Now });
        context.Turno.Add(new Turno { IdFormulario = fila.Id, IdUsuario = caso.IdUsuarioResponsable!.Value, Tipo = "Médico", FechaHora = DateTime.Now, Nota = "Control", Estado = "Pendiente" });
        await context.SaveChangesAsync();
        var historial = new Historial { IdFormulario = fila.Id, IdUsuario = caso.IdUsuarioResponsable!.Value, FechaCambio = DateTime.Now, Comentario = "Edición" };
        context.Historial.Add(historial);
        await context.SaveChangesAsync();
        context.HistorialDetalle.Add(new HistorialDetalle { IdHistorial = historial.Id, CampoModificado = "Comentarios", ValorAnterior = "texto viejo", ValorNuevo = "texto nuevo" });
        await context.SaveChangesAsync();

        var sut = new MantenimientoService(context, _enc, _raiz);
        await sut.CifrarDatosEnClaroAsync();

        var cifrado = context.Formulario.Single();
        Assert.StartsWith("ENC:", cifrado.NombreMenor);
        Assert.StartsWith("ENC:", cifrado.DNI);
        Assert.StartsWith("ENC:", cifrado.Comentarios);
        Assert.StartsWith("ENC:", context.Comentario.Single().Texto);
        Assert.StartsWith("ENC:", context.Turno.Single().Nota);
        var detalle = context.HistorialDetalle.Single(d => d.CampoModificado == "Comentarios");
        Assert.DoesNotContain("texto", detalle.ValorAnterior ?? "");

        var antes = cifrado.DNI;
        await sut.CifrarDatosEnClaroAsync();
        Assert.Equal(antes, context.Formulario.Single().DNI);
        Assert.Equal("46234567", _enc.Decrypt(context.Formulario.Single().DNI));
    }

    [Fact]
    public async Task Al_arrancar_se_cifran_los_adjuntos_viejos_en_disco()
    {
        using var context = TestDbContextFactory.Create();
        var caso = await SembrarCaso(context);
        var carpeta = Path.Combine(_raiz, "uploads", caso.Id.ToString());
        Directory.CreateDirectory(carpeta);
        await File.WriteAllTextAsync(Path.Combine(carpeta, "viejo.pdf"), "archivo en claro");
        context.Adjunto.Add(new Adjunto { IdFormulario = caso.Id, Nombre = "viejo.pdf", Ruta = $"/uploads/{caso.Id}/viejo.pdf" });
        await context.SaveChangesAsync();

        await new MantenimientoService(context, _enc, _raiz).CifrarDatosEnClaroAsync();

        var enDisco = await File.ReadAllBytesAsync(Path.Combine(carpeta, "viejo.pdf"));
        Assert.DoesNotContain("en claro", Encoding.UTF8.GetString(enDisco));
        var descargado = await new AdjuntoService(context, _raiz, _enc).ObtenerArchivoAsync(context.Adjunto.Single().Id);
        Assert.Equal("archivo en claro", Encoding.UTF8.GetString(descargado!.Value.Contenido));
    }
}
