using ResQ.Application.DTOs;
using ResQ.Application.Services;
using ResQ.Domain.Entities;
using ResQ.Infrastructure.Data;

namespace ResQ.Tests.Application;

public class ReporteServiceTests
{
    private static EncryptionService CrearEnc() => new("clave-de-prueba-para-los-tests-32b");

    private static ReporteService CrearSut(ResQDbContext context) => new(context, CrearEnc());

    /// <summary>
    /// Siembra los maestros y devuelve sus ids. Formulario tiene FK requeridas a
    /// Estado/Prioridad/Usuario/Entidad, y el proveedor InMemory descarta del
    /// Include cualquier fila cuya FK requerida no resuelva (ver nota en
    /// FormularioServiceTests).
    /// </summary>
    private static async Task<(int estadoId, int estado2Id, int prioridadId, int prioridad2Id,
        int usuarioId, int usuario2Id, int entidadId, int entidad2Id)> SembrarMaestros(ResQDbContext context)
    {
        var estado = new Estado { Nombre = "Sin Asignación", EsInicial = true, ColorBootstrap = "secondary" };
        var estado2 = new Estado { Nombre = "Terminado", EsFinal = true, ColorBootstrap = "success" };
        var prioridad = new Prioridad { Nombre = "Crítico", Descripcion = "-", EsCritica = true, ColorBootstrap = "danger" };
        var prioridad2 = new Prioridad { Nombre = "Bajo", Descripcion = "-", ColorBootstrap = "secondary" };
        var usuario = new Usuario
        {
            Nombre = "María", Apellido = "González", Mail = "m@resq.org",
            Contraseña = "h", FechaDeIngreso = DateTime.Now, IdRol = 1
        };
        var usuario2 = new Usuario
        {
            Nombre = "Juan", Apellido = "Pérez", Mail = "j@resq.org",
            Contraseña = "h", FechaDeIngreso = DateTime.Now, IdRol = 1
        };
        var entidad = new Entidad { Nombre = "Escuela N° 5" };
        var entidad2 = new Entidad { Nombre = "Hospital Central" };

        context.AddRange(estado, estado2, prioridad, prioridad2, usuario, usuario2, entidad, entidad2);
        await context.SaveChangesAsync();

        return (estado.Id, estado2.Id, prioridad.Id, prioridad2.Id,
                usuario.Id, usuario2.Id, entidad.Id, entidad2.Id);
    }

    private static Formulario CrearFormulario(
        EncryptionService enc, int estadoId, int prioridadId, int usuarioId, int entidadId,
        string codigoPostal, int? edad = null, DateTime? fechaCarga = null)
    {
        return new Formulario
        {
            NombreSolicitante = enc.Encrypt("Solicitante")!,
            MailSolicitante = enc.Encrypt("s@mail.com")!,
            TelefonoSolicitante = enc.Encrypt("011-1234-5678")!,
            NombreMenor = enc.Encrypt("Menor de Prueba"),
            DNI = enc.Encrypt("45123678"),
            Calle = enc.Encrypt("Rivadavia"),
            Altura = enc.Encrypt("345")!,
            CodigoPostal = enc.Encrypt(codigoPostal)!,
            Edad = edad,
            FechaCarga = fechaCarga ?? DateTime.Now,
            IdEstado = estadoId,
            IdPrioridad = prioridadId,
            IdUsuarioResponsable = usuarioId,
            EntidadId = entidadId
        };
    }

    [Fact]
    public async Task Sin_filtros_devuelve_todos_los_casos()
    {
        using var context = TestDbContextFactory.Create();
        var enc = CrearEnc();
        var m = await SembrarMaestros(context);
        context.Formulario.AddRange(
            CrearFormulario(enc, m.estadoId, m.prioridadId, m.usuarioId, m.entidadId, "1704"),
            CrearFormulario(enc, m.estado2Id, m.prioridad2Id, m.usuario2Id, m.entidad2Id, "1744"));
        await context.SaveChangesAsync();

        var resultado = await CrearSut(context).GenerarAsync(new ReporteFiltroDto());

        Assert.Equal(2, resultado.TotalCasos);
    }

    [Fact]
    public async Task Filtra_por_zona_aunque_el_codigo_postal_este_encriptado()
    {
        // Este es el nucleo de CRIT-02: CodigoPostal se guarda encriptado, asi
        // que el filtro no puede resolverse por SQL. Si alguien "optimizara"
        // este filtro moviendolo a un Where() de EF, dejaria de encontrar nada.
        using var context = TestDbContextFactory.Create();
        var enc = CrearEnc();
        var m = await SembrarMaestros(context);
        context.Formulario.AddRange(
            CrearFormulario(enc, m.estadoId, m.prioridadId, m.usuarioId, m.entidadId, "1704"),
            CrearFormulario(enc, m.estadoId, m.prioridadId, m.usuarioId, m.entidadId, "1704"),
            CrearFormulario(enc, m.estadoId, m.prioridadId, m.usuarioId, m.entidadId, "1744"));
        await context.SaveChangesAsync();

        var resultado = await CrearSut(context).GenerarAsync(new ReporteFiltroDto { CodigosPostales = new() { "1704" } });

        Assert.Equal(2, resultado.TotalCasos);
    }

    [Fact]
    public async Task Filtra_por_zona_sobre_datos_legados_sin_encriptar()
    {
        // Los formularios semilla de Inserts.sql tienen el codigo postal en
        // texto plano. Decrypt() los devuelve tal cual, asi que el filtro debe
        // encontrarlos igual que a los encriptados.
        using var context = TestDbContextFactory.Create();
        var enc = CrearEnc();
        var m = await SembrarMaestros(context);

        var legado = CrearFormulario(enc, m.estadoId, m.prioridadId, m.usuarioId, m.entidadId, "1704");
        legado.CodigoPostal = "1704"; // sin prefijo ENC:, como los datos semilla
        context.Formulario.Add(legado);
        await context.SaveChangesAsync();

        var resultado = await CrearSut(context).GenerarAsync(new ReporteFiltroDto { CodigosPostales = new() { "1704" } });

        Assert.Equal(1, resultado.TotalCasos);
    }

    [Fact]
    public async Task Filtra_por_estado_prioridad_responsable_y_entidad()
    {
        using var context = TestDbContextFactory.Create();
        var enc = CrearEnc();
        var m = await SembrarMaestros(context);
        context.Formulario.AddRange(
            CrearFormulario(enc, m.estadoId, m.prioridadId, m.usuarioId, m.entidadId, "1704"),
            CrearFormulario(enc, m.estado2Id, m.prioridad2Id, m.usuario2Id, m.entidad2Id, "1744"));
        await context.SaveChangesAsync();
        var sut = CrearSut(context);

        Assert.Equal(1, (await sut.GenerarAsync(new ReporteFiltroDto { EstadoIds = new() { m.estadoId } })).TotalCasos);
        Assert.Equal(1, (await sut.GenerarAsync(new ReporteFiltroDto { PrioridadIds = new() { m.prioridad2Id } })).TotalCasos);
        Assert.Equal(1, (await sut.GenerarAsync(new ReporteFiltroDto { ResponsableIds = new() { m.usuario2Id } })).TotalCasos);
        Assert.Equal(1, (await sut.GenerarAsync(new ReporteFiltroDto { EntidadIds = new() { m.entidadId } })).TotalCasos);
    }

    [Fact]
    public async Task Filtra_por_rango_de_edad_inclusive_en_ambos_extremos()
    {
        using var context = TestDbContextFactory.Create();
        var enc = CrearEnc();
        var m = await SembrarMaestros(context);
        context.Formulario.AddRange(
            CrearFormulario(enc, m.estadoId, m.prioridadId, m.usuarioId, m.entidadId, "1704", edad: 5),
            CrearFormulario(enc, m.estadoId, m.prioridadId, m.usuarioId, m.entidadId, "1704", edad: 10),
            CrearFormulario(enc, m.estadoId, m.prioridadId, m.usuarioId, m.entidadId, "1704", edad: 15));
        await context.SaveChangesAsync();

        var resultado = await CrearSut(context).GenerarAsync(new ReporteFiltroDto { EdadMin = 5, EdadMax = 10 });

        Assert.Equal(2, resultado.TotalCasos);
    }

    [Fact]
    public async Task El_filtro_hasta_incluye_los_casos_cargados_ese_mismo_dia()
    {
        // FechaHasta llega como fecha sin hora. Si se comparara con <=, un caso
        // cargado a las 14:30 del dia elegido quedaria afuera.
        using var context = TestDbContextFactory.Create();
        var enc = CrearEnc();
        var m = await SembrarMaestros(context);
        var elDia = new DateTime(2026, 3, 15);
        context.Formulario.Add(CrearFormulario(enc, m.estadoId, m.prioridadId, m.usuarioId, m.entidadId,
            "1704", fechaCarga: elDia.AddHours(14).AddMinutes(30)));
        await context.SaveChangesAsync();

        var resultado = await CrearSut(context).GenerarAsync(new ReporteFiltroDto { FechaHasta = elDia });

        Assert.Equal(1, resultado.TotalCasos);
    }

    [Fact]
    public async Task Filtra_por_criterio_de_evaluacion()
    {
        using var context = TestDbContextFactory.Create();
        var enc = CrearEnc();
        var m = await SembrarMaestros(context);

        var grupo = new Grupo { Nombre = "Vulnerabilidad Familiar" };
        context.Grupo.Add(grupo);
        await context.SaveChangesAsync();
        var criterio = new Criterio { IdGrupo = grupo.Id, Descripcion = "Ausentismo escolar" };
        context.Criterio.Add(criterio);

        var conCriterio = CrearFormulario(enc, m.estadoId, m.prioridadId, m.usuarioId, m.entidadId, "1704");
        var sinCriterio = CrearFormulario(enc, m.estadoId, m.prioridadId, m.usuarioId, m.entidadId, "1704");
        context.Formulario.AddRange(conCriterio, sinCriterio);
        await context.SaveChangesAsync();

        context.FormularioCriterio.Add(new FormularioCriterio
        {
            IdFormulario = conCriterio.Id,
            IdCriterio = criterio.Id
        });
        await context.SaveChangesAsync();

        var resultado = await CrearSut(context).GenerarAsync(new ReporteFiltroDto { CriterioIds = new() { criterio.Id } });

        Assert.Equal(1, resultado.TotalCasos);
    }

    [Fact]
    public async Task Los_filtros_se_combinan_con_AND()
    {
        using var context = TestDbContextFactory.Create();
        var enc = CrearEnc();
        var m = await SembrarMaestros(context);
        context.Formulario.AddRange(
            // Cumple los dos
            CrearFormulario(enc, m.estadoId, m.prioridadId, m.usuarioId, m.entidadId, "1704", edad: 8),
            // Cumple la zona pero no la edad
            CrearFormulario(enc, m.estadoId, m.prioridadId, m.usuarioId, m.entidadId, "1704", edad: 17),
            // Cumple la edad pero no la zona
            CrearFormulario(enc, m.estadoId, m.prioridadId, m.usuarioId, m.entidadId, "1744", edad: 8));
        await context.SaveChangesAsync();

        var resultado = await CrearSut(context).GenerarAsync(
            new ReporteFiltroDto { CodigosPostales = new() { "1704" }, EdadMax = 10 });

        Assert.Equal(1, resultado.TotalCasos);
    }

    [Fact]
    public async Task Las_estadisticas_se_calculan_sobre_el_resultado_filtrado()
    {
        // El punto de todo el sub-proyecto: los graficos deben reflejar lo
        // filtrado, no el total del sistema.
        using var context = TestDbContextFactory.Create();
        var enc = CrearEnc();
        var m = await SembrarMaestros(context);
        context.Formulario.AddRange(
            CrearFormulario(enc, m.estadoId, m.prioridadId, m.usuarioId, m.entidadId, "1704"),
            CrearFormulario(enc, m.estado2Id, m.prioridad2Id, m.usuario2Id, m.entidad2Id, "1744"),
            CrearFormulario(enc, m.estado2Id, m.prioridad2Id, m.usuario2Id, m.entidad2Id, "1744"));
        await context.SaveChangesAsync();

        var resultado = await CrearSut(context).GenerarAsync(new ReporteFiltroDto { CodigosPostales = new() { "1744" } });

        Assert.Equal(2, resultado.TotalCasos);
        Assert.Equal(0, resultado.CasosCriticos);   // el critico quedo fuera del filtro
        Assert.Equal(2, resultado.CasosPorEstado.Single(c => c.Nombre == "Terminado").Cantidad);
        Assert.Equal(0, resultado.CasosPorEstado.Single(c => c.Nombre == "Sin Asignación").Cantidad);
        Assert.Single(resultado.PorEstado);
        Assert.Equal("Terminado", resultado.PorEstado[0].Nombre);
        Assert.Equal("Juan Pérez", resultado.PorResponsable[0].Nombre);
    }

    [Fact]
    public async Task Las_metricas_dependen_de_las_marcas_y_no_de_los_nombres()
    {
        // Regresion de DT-05: antes CasosCriticos buscaba la prioridad "Crítico"
        // y CasosTerminados el estado "Terminado" por nombre. Renombrarlos desde
        // la base ponia los contadores en cero sin ningun aviso.
        using var context = TestDbContextFactory.Create();
        var enc = CrearEnc();
        var abierto = new Estado { Nombre = "Otro nombre para el inicial", EsInicial = true };
        var enCurso = new Estado { Nombre = "Esperando informe" };
        var cerrado = new Estado { Nombre = "Archivado", EsFinal = true };
        var urgente = new Prioridad { Nombre = "Urgentísimo", Descripcion = "-", EsCritica = true };
        var normal = new Prioridad { Nombre = "Normal", Descripcion = "-" };
        var usuario = new Usuario
        {
            Nombre = "A", Apellido = "B", Mail = "a@b.org", Contraseña = "h", FechaDeIngreso = DateTime.Now, IdRol = 1
        };
        var entidad = new Entidad { Nombre = "E" };
        context.AddRange(abierto, enCurso, cerrado, urgente, normal, usuario, entidad);
        await context.SaveChangesAsync();

        context.Formulario.AddRange(
            CrearFormulario(enc, abierto.Id, urgente.Id, usuario.Id, entidad.Id, "1704"),
            CrearFormulario(enc, enCurso.Id, normal.Id, usuario.Id, entidad.Id, "1704"),
            CrearFormulario(enc, enCurso.Id, normal.Id, usuario.Id, entidad.Id, "1704"),
            CrearFormulario(enc, cerrado.Id, urgente.Id, usuario.Id, entidad.Id, "1704"));
        await context.SaveChangesAsync();

        var resultado = await CrearSut(context).GenerarAsync(new ReporteFiltroDto());

        Assert.Equal(2, resultado.CasosCriticos);    // por EsCritica, aunque se llame "Urgentísimo"

        // Una entrada por estado de la base, con el nombre que tenga ahí.
        Assert.Equal(
            new[] { ("Otro nombre para el inicial", 1), ("Esperando informe", 2), ("Archivado", 1) },
            resultado.CasosPorEstado.Select(c => (c.Nombre, c.Cantidad)));
    }

    [Fact]
    public async Task Los_conteos_por_estado_traen_el_color_de_la_base()
    {
        using var context = TestDbContextFactory.Create();
        var enc = CrearEnc();
        var m = await SembrarMaestros(context);
        context.Formulario.Add(CrearFormulario(enc, m.estado2Id, m.prioridadId, m.usuarioId, m.entidadId, "1704"));
        await context.SaveChangesAsync();

        var resultado = await CrearSut(context).GenerarAsync(new ReporteFiltroDto());

        Assert.Equal("success", resultado.PorEstado.Single().Color);
        Assert.Equal("danger", resultado.PorPrioridad.Single().Color);
        Assert.Null(resultado.PorResponsable.Single().Color);
    }

    [Fact]
    public async Task Un_filtro_sin_coincidencias_devuelve_cero_sin_romper()
    {
        using var context = TestDbContextFactory.Create();
        var enc = CrearEnc();
        var m = await SembrarMaestros(context);
        context.Formulario.Add(CrearFormulario(enc, m.estadoId, m.prioridadId, m.usuarioId, m.entidadId, "1704"));
        await context.SaveChangesAsync();

        var resultado = await CrearSut(context).GenerarAsync(new ReporteFiltroDto { CodigosPostales = new() { "9999" } });

        Assert.Equal(0, resultado.TotalCasos);
        Assert.Empty(resultado.PorEstado);
        Assert.Empty(resultado.PorResponsable);
    }

    [Fact]
    public async Task GetOpcionesFiltro_devuelve_zonas_unicas_desencriptadas_y_ordenadas()
    {
        // Dos formularios con el mismo codigo postal tienen ciphertext distinto
        // (IV aleatorio por llamada), asi que un DISTINCT en SQL devolveria
        // duplicados. La deduplicacion tiene que pasar despues de desencriptar.
        using var context = TestDbContextFactory.Create();
        var enc = CrearEnc();
        var m = await SembrarMaestros(context);
        context.Formulario.AddRange(
            CrearFormulario(enc, m.estadoId, m.prioridadId, m.usuarioId, m.entidadId, "1744"),
            CrearFormulario(enc, m.estadoId, m.prioridadId, m.usuarioId, m.entidadId, "1744"),
            CrearFormulario(enc, m.estadoId, m.prioridadId, m.usuarioId, m.entidadId, "1704"));
        await context.SaveChangesAsync();

        var opciones = await CrearSut(context).GetOpcionesFiltroAsync();

        Assert.Equal(new[] { "1704", "1744" }, opciones.Zonas);
    }
}
