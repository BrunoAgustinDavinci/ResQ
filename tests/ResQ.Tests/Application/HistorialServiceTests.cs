using ResQ.Application.Services;
using ResQ.Domain.Entities;
using ResQ.Infrastructure.Data;

namespace ResQ.Tests.Application;

public class HistorialServiceTests
{
    private static async Task<(int FormularioId, int UsuarioId, Estado Sin, Estado Prog, Usuario Ana)> Sembrar(ResQDbContext context)
    {
        var sin = new Estado { Nombre = "Sin Asignación" };
        var prog = new Estado { Nombre = "En Progreso" };
        var alta = new Prioridad { Nombre = "Alto", Descripcion = "x" };
        var ana = new Usuario { Nombre = "Ana", Apellido = "López", Mail = "a@resq.org", Contraseña = "x", IdRol = 1 };
        var entidad = new Entidad { Nombre = "Escuela N° 5" };
        context.AddRange(sin, prog, alta, ana, entidad);
        var formulario = new Formulario { NombreSolicitante = "s", MailSolicitante = "s", TelefonoSolicitante = "s", Altura = "1", CodigoPostal = "1" };
        context.Add(formulario);
        await context.SaveChangesAsync();
        return (formulario.Id, ana.Id, sin, prog, ana);
    }

    [Fact]
    public async Task Registrar_agrega_una_entrada_con_su_detalle()
    {
        using var context = TestDbContextFactory.Create();
        var sut = new HistorialService(context, new EncryptionService("clave-de-prueba-para-los-tests-32b"));
        var (formularioId, usuarioId, _, _, _) = await Sembrar(context);

        await sut.RegistrarAsync(formularioId, usuarioId, "Adjunto agregado", "Adjunto", null, "informe.pdf");

        var entrada = Assert.Single(await sut.GetPorFormularioAsync(formularioId));
        Assert.Equal("Adjunto agregado", entrada.Comentario);
        Assert.Equal("Ana López", entrada.Autor);
        var detalle = Assert.Single(entrada.Detalles);
        Assert.Equal("Adjunto", detalle.CampoModificado);
        Assert.Equal("informe.pdf", detalle.ValorNuevo);
    }

    [Fact]
    public async Task Los_ids_se_muestran_como_nombres_legibles()
    {
        // El drag and drop y la reasignacion guardan ids ("1" -> "2"); en pantalla
        // tienen que leerse como "Estado: Sin Asignación -> En Progreso".
        using var context = TestDbContextFactory.Create();
        var sut = new HistorialService(context, new EncryptionService("clave-de-prueba-para-los-tests-32b"));
        var (formularioId, usuarioId, sin, prog, ana) = await Sembrar(context);

        var formularioService = new FormularioService(context, new EncryptionService("clave-de-prueba-para-los-tests-32b"), new ResQ.Tests.Web.FakeGeocodificacionService());
        await formularioService.CambiarEstadoAsync(formularioId, prog.Id, usuarioId);
        await sut.RegistrarAsync(formularioId, usuarioId, "Reasignación", "IdUsuarioResponsable", "999", ana.Id.ToString());

        var detalles = (await sut.GetPorFormularioAsync(formularioId)).SelectMany(h => h.Detalles).ToList();

        var estado = detalles.Single(d => d.CampoModificado == "Estado");
        Assert.Equal("En Progreso", estado.ValorNuevo);

        var responsable = detalles.Single(d => d.CampoModificado == "Responsable");
        Assert.Equal("Ana López", responsable.ValorNuevo);
        Assert.Equal("999", responsable.ValorAnterior);   // id que ya no existe: se muestra tal cual
    }

    /// <summary>HIS-01: el contenido de un comentario se guarda cifrado (puede
    /// tener datos sensibles), pero se lee legible por quien tiene acceso al caso.</summary>
    [Fact]
    public async Task El_campo_Comentario_se_guarda_cifrado_y_se_lee_legible()
    {
        using var context = TestDbContextFactory.Create();
        var sut = new HistorialService(context, new EncryptionService("clave-de-prueba-para-los-tests-32b"));
        var (formularioId, usuarioId, _, _, _) = await Sembrar(context);

        await sut.RegistrarAsync(formularioId, usuarioId, "Comentario publicado", "Comentario", null, "Visita a la familia, todo en orden.");

        Assert.DoesNotContain("familia", context.HistorialDetalle.Single().ValorNuevo ?? "");
        var detalle = (await sut.GetPorFormularioAsync(formularioId)).Single().Detalles.Single();
        Assert.Equal("Visita a la familia, todo en orden.", detalle.ValorNuevo);
    }

    [Fact]
    public async Task Los_valores_que_ya_son_texto_no_se_tocan()
    {
        // Los datos semilla guardan nombres ("Sin Asignación") y no ids.
        using var context = TestDbContextFactory.Create();
        var sut = new HistorialService(context, new EncryptionService("clave-de-prueba-para-los-tests-32b"));
        var (formularioId, usuarioId, _, _, _) = await Sembrar(context);

        await sut.RegistrarAsync(formularioId, usuarioId, "x", "IdEstado", "Sin Asignación", "En Progreso");

        var detalle = (await sut.GetPorFormularioAsync(formularioId)).Single().Detalles.Single();
        Assert.Equal("Sin Asignación", detalle.ValorAnterior);
        Assert.Equal("En Progreso", detalle.ValorNuevo);
    }
}
