using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ResQ.Application.DTOs;
using ResQ.Application.Interfaces;
using ResQ.Application.Services;
using ResQ.Domain.Common;
using ResQ.Web.Models;
using System.Diagnostics;
using System.Security.Claims;

namespace ResQ.Web.Controllers;

[Authorize]
public class HomeController : Controller
{
    private readonly ILogger<HomeController> _logger;
    private readonly IFormularioService _formularioService;
    private readonly ICatalogoService _catalogoService;
    private readonly IAdjuntoService _adjuntoService;
    private readonly IHistorialService _historialService;
    private readonly IComentarioService _comentarioService;
    private readonly ITurnoService _turnoService;
    private readonly INotificacionService _notificacionService;
    private readonly IUsuarioService _usuarioService;
    private readonly IGrupoFamiliarService _grupoFamiliarService;

    public HomeController(
        ILogger<HomeController> logger,
        IFormularioService formularioService,
        ICatalogoService catalogoService,
        IAdjuntoService adjuntoService,
        IHistorialService historialService,
        IComentarioService comentarioService,
        ITurnoService turnoService,
        INotificacionService notificacionService,
        IUsuarioService usuarioService,
        IGrupoFamiliarService grupoFamiliarService)
    {
        _logger = logger;
        _formularioService = formularioService;
        _catalogoService = catalogoService;
        _adjuntoService = adjuntoService;
        _historialService = historialService;
        _comentarioService = comentarioService;
        _turnoService = turnoService;
        _notificacionService = notificacionService;
        _usuarioService = usuarioService;
        _grupoFamiliarService = grupoFamiliarService;
    }

    private int UsuarioActualId =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 1;

    private string UsuarioActualNombre => User.Identity?.Name ?? "Alguien";

    // ---------------------------------------------------------------
    // SEC-01: un operador solo ve y opera los casos que tiene asignados.
    // Administrador y Supervisor ven todo.
    // ---------------------------------------------------------------
    private bool VeTodosLosCasos =>
        User.IsInRole(RolesSistema.Supervisor);

    private bool PuedeOperarSobre(int? idUsuarioResponsable) =>
        VeTodosLosCasos || idUsuarioResponsable == UsuarioActualId;

    /// <summary>
    /// Carga el caso y valida que el usuario actual pueda operarlo. Devuelve
    /// null (formulario inexistente o sin permiso) para que el caller responda
    /// NotFound: distinguir "no existe" de "no es tuyo" le regala a un atacante
    /// informacion sobre que IDs son validos.
    /// </summary>
    private async Task<FormularioDto?> ObtenerCasoAccesibleAsync(int formularioId)
    {
        var formulario = await _formularioService.GetByIdAsync(formularioId);
        if (formulario == null || !PuedeOperarSobre(formulario.IdUsuarioResponsable)) return null;
        return formulario;
    }

    /// <summary>
    /// Avisa al responsable del caso. NotificarAsync ya descarta el aviso cuando
    /// el responsable es quien hizo la accion.
    /// </summary>
    private Task AvisarAlResponsableAsync(int? responsableId, int formularioId, string tipo, string texto) =>
        responsableId is null ? Task.CompletedTask : _notificacionService.NotificarAsync(responsableId.Value, UsuarioActualId, tipo, texto, $"/Home/AbrirCaso/{formularioId}");

    /// <summary>
    /// Destino de los links de las notificaciones: abre el detalle del caso. Buscar
    /// por numero no sirve (el 1 tambien trae el 11, el 101...).
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> AbrirCaso(int id)
    {
        var formulario = await ObtenerCasoAccesibleAsync(id);
        return formulario == null ? RedirectToAction(nameof(Index)) : Redirect($"/?abrir={formulario.Codigo}");
    }

    /// <summary>
    /// Un operador no puede archivar. Cuando pasa un caso a un estado final (Terminado) se avisa a los supervisores.
    /// Devuelve false si el cambio no esta permitido.
    /// </summary>
    private async Task<bool> PermiteEstadoAsync(int estadoId)
    {
        var estado = (await _catalogoService.GetEstadosAsync()).FirstOrDefault(e => e.Id == estadoId);
        return estado is not null && (VeTodosLosCasos || !estado.EsArchivo);
    }

    private async Task AvisarSiTerminoUnOperadorAsync(int estadoId, int formularioId)
    {
        if (VeTodosLosCasos) return;
        var estado = (await _catalogoService.GetEstadosAsync()).FirstOrDefault(e => e.Id == estadoId);
        if (estado is not { EsFinal: true, EsArchivo: false }) return;

        var supervisores = (await _usuarioService.GetAllAsync()).Where(u => u.NombreRol == RolesSistema.Supervisor && u.Id != UsuarioActualId);
        foreach (var supervisor in supervisores)
            await _notificacionService.NotificarAsync(supervisor.Id, UsuarioActualId, NotificacionService.TipoEstado,
                $"{UsuarioActualNombre} terminó el caso {Caso(formularioId)}", $"/Home/AbrirCaso/{formularioId}");
    }

    private static string Caso(int id) => $"#SIT-{id:D3}";

    // ---------------------------------------------------------------
    // SEG-03: los adjuntos quedan bloqueados hasta reingresar la contraseña.
    // El desbloqueo es por sesion (no por usuario en la base) y dura poco: es
    // una barrera contra "alguien se sento en mi pc con la sesion abierta", no
    // un permiso nuevo que haya que administrar en ningun lado.
    // ---------------------------------------------------------------
    private const string SessionKeyAdjuntosDesbloqueados = "AdjuntosDesbloqueadosHasta";
    private static readonly TimeSpan VentanaDesbloqueoAdjuntos = TimeSpan.FromMinutes(15);

    private bool AdjuntosDesbloqueados =>
        DateTime.TryParse(HttpContext.Session.GetString(SessionKeyAdjuntosDesbloqueados), out var hasta)
        && hasta > DateTime.Now;

    [HttpPost]
    public async Task<IActionResult> DesbloquearAdjuntos([FromBody] string contrasena)
    {
        var mail = User.FindFirstValue(ClaimTypes.Email);
        if (string.IsNullOrEmpty(mail)) return Json(new { success = false, message = "Sesión inválida." });

        if (!await _usuarioService.ValidateCredentialsAsync(mail, contrasena))
            return Json(new { success = false, message = "Contraseña incorrecta." });

        HttpContext.Session.SetString(SessionKeyAdjuntosDesbloqueados,
            DateTime.Now.Add(VentanaDesbloqueoAdjuntos).ToString("o"));
        return Json(new { success = true });
    }

    public async Task<IActionResult> Index(string? searchTerm, int[]? estadoIds = null, int[]? prioridadIds = null, int[]? responsableIds = null, int[]? grupoIds = null, bool archivados = false)
    {
        try
        {
            var formularios = await _formularioService.GetAllAsync();

            if (!VeTodosLosCasos)
                formularios = formularios.Where(f => f.IdUsuarioResponsable == UsuarioActualId);

            if (!string.IsNullOrEmpty(searchTerm))
                formularios = formularios.Where(f => CoincideConLaBusqueda(f, searchTerm));

            estadoIds ??= []; prioridadIds ??= []; responsableIds ??= []; grupoIds ??= [];

            if (estadoIds.Length > 0)
                formularios = formularios.Where(f => estadoIds.Contains(f.IdEstado));

            if (prioridadIds.Length > 0)
                formularios = formularios.Where(f => prioridadIds.Contains(f.IdPrioridad));

            // 0 = casos sin asignar.
            if (responsableIds.Length > 0)
                formularios = formularios.Where(f => responsableIds.Contains(f.IdUsuarioResponsable ?? 0));

            if (grupoIds.Length > 0)
                formularios = formularios.Where(f => f.GruposConProblemas.Any(g => grupoIds.Contains(g)));

            var estados = await _catalogoService.GetEstadosAsync();
            var prioridades = await _catalogoService.GetPrioridadesAsync();
            var usuarios = await _catalogoService.GetUsuariosAsync();

            // Que estados se muestran como columna: el operador no ve "Terminado" ni "Archivado" (el estado
            // sigue disponible para elegirlo en el detalle); el supervisor ve "Archivado" solo si lo pide.
            estados = estados.Where(e => VeTodosLosCasos ? (!e.EsArchivo || archivados) : !e.EsFinal).ToList();
            var visibles = estados.Select(e => e.Id).ToHashSet();
            formularios = formularios.Where(f => visibles.Contains(f.IdEstado));

            var colorPorPrioridad = prioridades.ToDictionary(p => p.Id, p => p.ColorBootstrap);
            var criticas = prioridades.Where(p => p.EsCritica).Select(p => p.Id).ToHashSet();

            // Se conserva el IdEstado junto a cada card para agruparlas por columna.
            var cards = formularios.Select(f => (
                Card: new SituacionCardViewModel
                {
                    Id = f.Id,
                    Codigo = f.Codigo,
                    Latitud = f.Latitud,
                    Longitud = f.Longitud,
                    NombreMenor = f.NombreMenor ?? "Sin nombre",
                    FechaCarga = f.FechaCarga,
                    UltimaModificacion = f.UltimaModificacion,
                    GruposIds = f.GruposConProblemas,
                    NombreResponsable = f.NombreResponsable,
                    NombrePrioridad = f.NombrePrioridad ?? "Sin prioridad",
                    ClasePrioridad = ClaseBadge(colorPorPrioridad.GetValueOrDefault(f.IdPrioridad)),
                    TipoGrupo = f.TipoGrupo,
                    Edad = f.Edad,
                    NombreEntidad = f.NombreEntidad,
                    IdResponsable = f.IdUsuarioResponsable,
                    EsCritica = criticas.Contains(f.IdPrioridad)
                },
                EstadoId: f.IdEstado
            )).ToList();

            var viewModel = new HomeIndexViewModel
            {
                SearchTerm = searchTerm,
                EstadoIds = estadoIds.ToList(),
                PrioridadIds = prioridadIds.ToList(),
                ResponsableIds = responsableIds.ToList(),
                GrupoIds = grupoIds.ToList(),
                VerArchivados = VeTodosLosCasos && archivados,
                Situaciones = cards.Select(c => c.Card).ToList(),
                // Columnas en el orden y con los colores definidos en la tabla Estado.
                // "Sin asignación" no es un estado: es la columna de los casos sin responsable (solo la ve quien ve todos).
                Columnas = (VeTodosLosCasos
                        ? new[] { new KanbanColumnaViewModel
                            {
                                EstadoId = 0, Titulo = "Sin asignación", Color = "#8A8178", Badge = "secondary",
                                Situaciones = cards.Where(c => c.Card.IdResponsable == null).Select(c => c.Card).ToList()
                            } }
                        : Array.Empty<KanbanColumnaViewModel>())
                    .Concat(estados
                    .Select(e => new KanbanColumnaViewModel
                    {
                        EstadoId = e.Id,
                        Titulo = e.Nombre,
                        Color = e.ColorHex,
                        Badge = e.ColorBootstrap,
                        EsEstadoFinal = e.EsFinal,
                        Situaciones = cards.Where(c => c.EstadoId == e.Id && c.Card.IdResponsable != null).Select(c => c.Card).ToList()
                    }))
                    .ToList(),
                Estados = estados.Select(e => new EstadoViewModel { Id = e.Id, Nombre = e.Nombre }).ToList(),
                Prioridades = prioridades.Select(p => new PrioridadViewModel { Id = p.Id, Nombre = p.Nombre }).ToList(),
                Usuarios = usuarios.Select(u => new UsuarioViewModel { Id = u.Id, NombreCompleto = u.Nombre }).ToList(),
                Grupos = (await _catalogoService.GetGruposConCriteriosAsync())
                    .Select(g => new GrupoViewModel { Id = g.Id, Nombre = g.Nombre })
                    .ToList()
            };

            return View(viewModel);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al cargar situaciones");
            return View(new HomeIndexViewModel());
        }
    }

    /// <summary>
    /// El numero de situacion que se ve en pantalla es #SIT-012 (con ceros y
    /// prefijo), pero el Id de la base es 12. Se sacan los digitos de lo que se
    /// escribio para poder buscar "012", "SIT-012" o "12" y que las tres
    /// encuentren el mismo caso.
    /// </summary>
    private static bool CoincideConLaBusqueda(FormularioDto f, string searchTerm)
    {
        var soloDigitos = new string(searchTerm.Where(char.IsDigit).ToArray());

        return f.Id.ToString().Contains(searchTerm) ||
               (soloDigitos.Length > 0 && f.Id.ToString("D3").Contains(soloDigitos)) ||
               NormalizadorTexto.Contiene(f.NombreMenor, searchTerm);
    }

    /// <summary>
    /// NAV-01: autocompletado del buscador de arriba. Mismo criterio de busqueda
    /// y mismo alcance que la pantalla de Situaciones (un operador ve solo los suyos).
    /// </summary>
    public async Task<IActionResult> BuscarSituaciones(string? q)
    {
        q = q?.Trim();
        if (string.IsNullOrEmpty(q) || q.Length < 2) return Json(Array.Empty<object>());

        var formularios = await _formularioService.GetAllAsync();
        if (!VeTodosLosCasos)
            formularios = formularios.Where(f => f.IdUsuarioResponsable == UsuarioActualId);

        return Json(formularios
            .Where(f => CoincideConLaBusqueda(f, q))
            .OrderBy(f => f.Id)
            .Take(8)
            .Select(f => new { codigo = f.Codigo, numero = $"#SIT-{f.Id:D3}", nombre = f.NombreMenor ?? "Sin nombre" }));
    }

    [HttpPost]
    public async Task<IActionResult> CambiarEstado([FromBody] CambiarEstadoRequest request)
    {
        try
        {
            var formulario = await ObtenerCasoAccesibleAsync(request.FormularioId);
            if (formulario == null) return NotFound();
            if (!await PermiteEstadoAsync(request.NuevoEstadoId))
                return Json(new { success = false, message = "Ese estado no está disponible." });

            await _formularioService.CambiarEstadoAsync(
                request.FormularioId,
                request.NuevoEstadoId,
                UsuarioActualId,
                "Estado cambiado desde el tablero Kanban");

            var estados = await _catalogoService.GetEstadosAsync();
            var nuevo = estados.FirstOrDefault(e => e.Id == request.NuevoEstadoId)?.Nombre ?? "otro estado";
            await AvisarAlResponsableAsync(formulario.IdUsuarioResponsable, formulario.Id,
                NotificacionService.TipoEstado,
                $"{UsuarioActualNombre} pasó el caso {Caso(formulario.Id)} a {nuevo}");
            await AvisarSiTerminoUnOperadorAsync(request.NuevoEstadoId, formulario.Id);

            return Json(new { success = true });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al cambiar estado");
            return Json(new { success = false, message = "No se pudo cambiar el estado del caso." });
        }
    }

    // SEC-02: el detalle se pide por un codigo no adivinable, no por el Id
    // secuencial de la base.
    public async Task<IActionResult> GetSituacionDetalle(Guid id)  // se llama "id" para que bindee con la ruta {id}
    {
        try
        {
            var idResuelto = await _formularioService.GetIdByCodigoAsync(id);
            if (idResuelto == null) return NotFound();
            var formularioId = idResuelto.Value;

            var formulario = await ObtenerCasoAccesibleAsync(formularioId);
            if (formulario == null) return NotFound();

            var usuarios = await _catalogoService.GetUsuariosAsync();

            ViewBag.Usuarios = usuarios
                .Select(u => new UsuarioViewModel { Id = u.Id, NombreCompleto = u.Nombre })
                .ToList();
            ViewBag.Adjuntos = await _adjuntoService.GetPorFormularioAsync(formularioId);
            ViewBag.Historial = await _historialService.GetPorFormularioAsync(formularioId);
            ViewBag.Comentarios = await _comentarioService.GetPorFormularioAsync(formularioId);
            ViewBag.Turnos = await _turnoService.GetPorFormularioAsync(formularioId);
            ViewBag.UsuarioActualId = UsuarioActualId;
            // El operador no ve "Archivado".
            ViewBag.Estados = (await _catalogoService.GetEstadosAsync()).Where(e => VeTodosLosCasos || !e.EsArchivo).ToList();
            ViewBag.Prioridades = await _catalogoService.GetPrioridadesAsync();
            ViewBag.ExtensionesAdjunto = string.Join(",", _adjuntoService.ExtensionesPermitidas);
            ViewBag.AdjuntosDesbloqueados = AdjuntosDesbloqueados;
            var hermanos = await _grupoFamiliarService.GetHermanosAsync(formularioId);
            ViewBag.Hermanos = hermanos;
            // Para el buscador de "Grupo familiar": los casos del usuario (todos, si es admin o supervisor).
            if (hermanos.Count == 0)
                ViewBag.CasosVinculables = (await _formularioService.GetAllAsync())
                    .Where(f => f.Id != formularioId && PuedeOperarSobre(f.IdUsuarioResponsable))
                    .OrderBy(f => f.Id)
                    .Select(f => (f.Id, Nombre: f.NombreMenor ?? "Sin nombre"))
                    .ToList();

            return PartialView("_SituacionDetalle", formulario);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al cargar detalle de situación {Codigo}", id);
            return StatusCode(500, "Error al cargar los detalles");
        }
    }

    [HttpPost]
    public async Task<IActionResult> AsignarResponsable([FromBody] AsignarResponsableRequest request)
    {
        try
        {
            if (await ObtenerCasoAccesibleAsync(request.FormularioId) == null) return NotFound();

            await _formularioService.AsignarResponsableAsync(
                request.FormularioId, request.UsuarioId, UsuarioActualId);

            await AvisarAlResponsableAsync(request.UsuarioId, request.FormularioId,
                NotificacionService.TipoAsignacion,
                $"Caso {Caso(request.FormularioId)} asignado por {UsuarioActualNombre}");

            return Json(new { success = true });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al asignar responsable");
            return Json(new { success = false, message = "No se pudo asignar el responsable." });
        }
    }

    [HttpPost]
    public async Task<IActionResult> SubirAdjunto(int formularioId, IFormFile? archivo)
    {
        try
        {
            if (await ObtenerCasoAccesibleAsync(formularioId) == null) return NotFound();

            if (archivo is null || archivo.Length == 0)
                return Json(new { success = false, message = "Archivo vacío." });

            using var contenido = archivo.OpenReadStream();
            var resultado = await _adjuntoService.GuardarAsync(
                formularioId, archivo.FileName, archivo.Length, contenido);
            if (resultado.Exito)
                await _historialService.RegistrarAsync(formularioId, UsuarioActualId, "Adjunto agregado",
                    "Adjunto", null, resultado.Descripcion);

            return Json(new { success = resultado.Exito, message = resultado.Motivo });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al subir adjunto");
            return Json(new { success = false, message = "No se pudo guardar el archivo." });
        }
    }

    /// <summary>
    /// Entrega un adjunto. El controller tiene [Authorize], asi que sin sesion
    /// no hay archivo: por eso los adjuntos ya no viven en wwwroot. Ademas
    /// (SEG-03) exige haber reingresado la contraseña hace poco: el chequeo va
    /// en el servidor y no solo ocultando el link, porque la URL es adivinable
    /// (/Home/DescargarAdjunto/{id}) para cualquiera con sesion iniciada.
    /// </summary>
    public async Task<IActionResult> DescargarAdjunto(int id)
    {
        if (!AdjuntosDesbloqueados)
            return StatusCode(StatusCodes.Status403Forbidden,
                "Se requiere ingresar nuevamente la contraseña para ver los adjuntos.");

        var formularioId = await _adjuntoService.GetFormularioIdAsync(id);
        if (formularioId == null || await ObtenerCasoAccesibleAsync(formularioId.Value) == null) return NotFound();

        var archivo = await _adjuntoService.ObtenerArchivoAsync(id);
        if (archivo is null) return NotFound();

        var proveedor = new Microsoft.AspNetCore.StaticFiles.FileExtensionContentTypeProvider();
        if (!proveedor.TryGetContentType(archivo.Value.Nombre, out var tipo)) tipo = "application/octet-stream";

        // Sin fileDownloadName el navegador abre PDF e imagenes en la pestaña en
        // vez de descargarlos, que es lo comodo para revisar un caso.
        return File(archivo.Value.Contenido, tipo);
    }

    /// <summary>Solo el supervisor borra casos. Se borra todo: historial, comentarios, turnos y adjuntos (incluidos los archivos).</summary>
    [HttpPost]
    [Authorize(Roles = RolesSistema.Supervisor)]
    public async Task<IActionResult> EliminarCaso([FromBody] int formularioId)
    {
        try
        {
            var caso = await ObtenerCasoAccesibleAsync(formularioId);
            if (caso == null) return Json(new { success = false, message = "El caso no existe." });

            foreach (var adjunto in await _adjuntoService.GetPorFormularioAsync(formularioId))
                await _adjuntoService.EliminarAsync(adjunto.Id);

            await _formularioService.DeleteAsync(formularioId);

            // Queda constancia en el log del sistema (sin datos personales del menor).
            await HttpContext.RequestServices.GetRequiredService<IAuditoriaService>()
                .RegistrarAsync(UsuarioActualId, "Eliminar", "Formulario", $"Caso {Caso(formularioId)} eliminado.");

            return Json(new { success = true });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al eliminar el caso {Id}", formularioId);
            return Json(new { success = false, message = "No se pudo eliminar el caso." });
        }
    }

    [HttpPost]
    public async Task<IActionResult> EliminarAdjunto([FromBody] int adjuntoId)
    {
        try
        {
            var formularioId = await _adjuntoService.GetFormularioIdAsync(adjuntoId);
            if (formularioId == null || await ObtenerCasoAccesibleAsync(formularioId.Value) == null)
                return Json(new { success = false, message = "El adjunto no existe." });

            var resultado = await _adjuntoService.EliminarAsync(adjuntoId);
            if (resultado.Exito)
                await _historialService.RegistrarAsync(resultado.IdFormulario, UsuarioActualId, "Adjunto eliminado",
                    "Adjunto", resultado.Descripcion, null);
            return Json(new { success = resultado.Exito, message = resultado.Motivo });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al eliminar adjunto");
            return Json(new { success = false, message = "No se pudo eliminar el adjunto." });
        }
    }

    /// <summary>
    /// Guarda lo editado en el modal de detalle. Las mismas reglas que el alta
    /// (ReglasFormulario) se validan aca: el modal tiene validacion HTML5, pero
    /// el servidor no puede confiar en que el pedido venga de esa pantalla.
    /// </summary>
    [HttpPost]
    public async Task<IActionResult> GuardarDetalle([FromBody] DetalleSituacionRequest request)
    {
        if (!ModelState.IsValid)
        {
            var errores = ModelState
                .Where(e => e.Value?.Errors.Count > 0)
                .ToDictionary(e => e.Key, e => e.Value!.Errors.First().ErrorMessage);
            return Json(new { success = false, message = "Revisar los campos marcados.", errores });
        }

        try
        {
            var formulario = await ObtenerCasoAccesibleAsync(request.Id);
            if (formulario == null) return Json(new { success = false, message = "El caso no existe." });

            formulario.NombreMenor = request.NombreMenor.Trim();
            formulario.DNI = string.IsNullOrWhiteSpace(request.DNI) ? null : request.DNI.Trim();
            formulario.FechaNacimiento = request.FechaNacimiento;
            formulario.Edad = CalcularEdad(request.FechaNacimiento) ?? formulario.Edad;
            formulario.Calle = string.IsNullOrWhiteSpace(request.Calle) ? null : request.Calle.Trim();
            formulario.Altura = request.Altura.Trim();
            formulario.CodigoPostal = request.CodigoPostal.Trim().ToUpperInvariant();
            formulario.Latitud = request.Latitud;
            formulario.Longitud = request.Longitud;
            formulario.Localidad = request.Localidad;
            formulario.IdDepartamentoGeoref = request.IdDepartamentoGeoref;
            var estadoAnterior = formulario.IdEstado;
            formulario.IdPrioridad = request.IdPrioridad;   // UpdateAsync lo registra en el historial

            await _formularioService.UpdateAsync(formulario, UsuarioActualId);

            if (request.IdEstado != estadoAnterior)
            {
                if (!await PermiteEstadoAsync(request.IdEstado))
                    return Json(new { success = false, message = "Ese estado no está disponible." });
                await _formularioService.CambiarEstadoAsync(request.Id, request.IdEstado, UsuarioActualId,
                    "Estado cambiado desde el detalle");

                var estados = await _catalogoService.GetEstadosAsync();
                var nuevo = estados.FirstOrDefault(e => e.Id == request.IdEstado)?.Nombre ?? "otro estado";
                await AvisarAlResponsableAsync(formulario.IdUsuarioResponsable, request.Id,
                    NotificacionService.TipoEstado,
                    $"{UsuarioActualNombre} pasó el caso {Caso(request.Id)} a {nuevo}");
                await AvisarSiTerminoUnOperadorAsync(request.IdEstado, request.Id);
            }

            // Solo administrador y supervisor reasignan; 0 = sin asignación.
            int? nuevoResponsable = request.IdUsuarioResponsable > 0 ? request.IdUsuarioResponsable : null;
            if (VeTodosLosCasos && nuevoResponsable != formulario.IdUsuarioResponsable)
            {
                await _formularioService.AsignarResponsableAsync(request.Id, nuevoResponsable, UsuarioActualId);
                await AvisarAlResponsableAsync(nuevoResponsable, request.Id,
                    NotificacionService.TipoAsignacion,
                    $"Caso {Caso(request.Id)} asignado por {UsuarioActualNombre}");
            }

            return Json(new { success = true });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error al guardar el detalle del caso {Id}", request.Id);
            return Json(new { success = false, message = "No se pudieron guardar los cambios." });
        }
    }

    [HttpPost]
    public async Task<IActionResult> GuardarTurno([FromBody] TurnoDto turno)
    {
        // En un alta el caso viene en el DTO; en una edicion GuardarAsync ignora
        // ese campo y mantiene el caso real del turno, asi que el permiso se
        // valida contra el caso real y no contra lo que mande el pedido.
        var idFormularioReal = turno.Id == 0 ? turno.IdFormulario : await _turnoService.GetFormularioIdAsync(turno.Id);
        if (idFormularioReal == null || await ObtenerCasoAccesibleAsync(idFormularioReal.Value) == null)
            return Json(new { success = false, message = "El caso no existe." });

        var resultado = await _turnoService.GuardarAsync(turno, UsuarioActualId);
        if (resultado.Exito)
            await _historialService.RegistrarAsync(resultado.IdFormulario, UsuarioActualId,
                turno.Id == 0 ? "Turno agregado" : "Turno modificado", "Turno", null, resultado.Descripcion);

        return Json(new { success = resultado.Exito, message = resultado.Motivo });
    }

    [HttpPost]
    public async Task<IActionResult> EliminarTurno([FromBody] int turnoId)
    {
        var idFormulario = await _turnoService.GetFormularioIdAsync(turnoId);
        if (idFormulario == null || await ObtenerCasoAccesibleAsync(idFormulario.Value) == null)
            return Json(new { success = false, message = "El turno no existe." });

        var resultado = await _turnoService.EliminarAsync(turnoId);
        if (resultado.Exito && resultado.IdFormulario > 0)
            await _historialService.RegistrarAsync(resultado.IdFormulario, UsuarioActualId,
                "Turno eliminado", "Turno", resultado.Descripcion, null);

        return Json(new { success = resultado.Exito, message = resultado.Motivo });
    }

    [HttpPost]
    public async Task<IActionResult> VincularFamiliar([FromBody] VincularFamiliarRequest request)
    {
        if (await ObtenerCasoAccesibleAsync(request.FormularioId) == null
            || await ObtenerCasoAccesibleAsync(request.OtroFormularioId) == null)
            return Json(new { success = false, message = "El caso no existe." });

        var resultado = await _grupoFamiliarService.VincularAsync(
            request.FormularioId, request.OtroFormularioId, UsuarioActualId);
        return Json(new { success = resultado.Exito, message = resultado.Motivo });
    }

    [HttpPost]
    public async Task<IActionResult> DesvincularFamiliar([FromBody] int formularioId)
    {
        if (await ObtenerCasoAccesibleAsync(formularioId) == null)
            return Json(new { success = false, message = "El caso no existe." });

        var resultado = await _grupoFamiliarService.DesvincularAsync(formularioId, UsuarioActualId);
        return Json(new { success = resultado.Exito, message = resultado.Motivo });
    }

    [HttpPost]
    public async Task<IActionResult> PublicarComentario([FromBody] ComentarioRequest request)
    {
        if (await ObtenerCasoAccesibleAsync(request.FormularioId) == null)
            return Json(new { success = false, message = "El caso no existe." });

        var resultado = await _comentarioService.PublicarAsync(request.FormularioId, UsuarioActualId, request.Texto ?? "");
        if (resultado.Exito)
        {
            // HIS-01: el contenido real queda en el historial, cifrado (ver
            // HistorialService), no un texto generico sin informacion.
            await _historialService.RegistrarAsync(resultado.IdFormulario, UsuarioActualId, "Comentario publicado",
                "Comentario", null, request.Texto);

            var formulario = await _formularioService.GetByIdAsync(resultado.IdFormulario);
            if (formulario != null)
                await AvisarAlResponsableAsync(formulario.IdUsuarioResponsable, formulario.Id,
                    NotificacionService.TipoComentario,
                    $"{UsuarioActualNombre} comentó en el caso {Caso(formulario.Id)}");
        }
        return Json(new { success = resultado.Exito, message = resultado.Motivo });
    }

    [HttpPost]
    public async Task<IActionResult> EditarComentario([FromBody] ComentarioRequest request)
    {
        var idFormulario = await _comentarioService.GetFormularioIdAsync(request.ComentarioId);
        if (idFormulario == null || await ObtenerCasoAccesibleAsync(idFormulario.Value) == null)
            return Json(new { success = false, message = "El comentario no existe." });

        var resultado = await _comentarioService.EditarAsync(request.ComentarioId, UsuarioActualId, request.Texto ?? "");
        if (resultado.Exito)
            await _historialService.RegistrarAsync(resultado.IdFormulario, UsuarioActualId, "Comentario editado",
                "Comentario", resultado.Descripcion, request.Texto);
        return Json(new { success = resultado.Exito, message = resultado.Motivo });
    }

    private static int? CalcularEdad(DateTime? nacimiento)
    {
        if (nacimiento is not DateTime fecha) return null;
        var hoy = DateTime.Today;
        var edad = hoy.Year - fecha.Year;
        if (fecha.Date > hoy.AddYears(-edad)) edad--;
        return edad;
    }

    public IActionResult Privacy() => View();

    /// <summary>Pagina de error: si la causa es la base de datos se muestra "servicio no disponible" (503).</summary>
    [AllowAnonymous]
    [ResponseCache(Duration = 0, Location = ResponseCacheLocation.None, NoStore = true)]
    public IActionResult Error()
    {
        for (var ex = HttpContext.Features.Get<Microsoft.AspNetCore.Diagnostics.IExceptionHandlerFeature>()?.Error; ex != null; ex = ex.InnerException)
        {
            if (ex is Microsoft.Data.SqlClient.SqlException)
            {
                Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
                return View("NoDisponible");
            }
        }

        return View(new ErrorViewModel { RequestId = Activity.Current?.Id ?? HttpContext.TraceIdentifier });
    }

    /// <summary>
    /// Clases de Bootstrap para el badge de prioridad de una tarjeta, a partir del
    /// color guardado en la tabla Prioridad. Antes se decidía por el nombre
    /// ("crítico", "alto"...) y usaba clases propias del layout.
    /// </summary>
    private static string ClaseBadge(string? colorBootstrap)
    {
        var color = string.IsNullOrWhiteSpace(colorBootstrap) ? "secondary" : colorBootstrap;
        return $"bg-{color}-subtle text-{color}-emphasis";
    }
}

public class CambiarEstadoRequest
{
    public int FormularioId { get; set; }
    public int NuevoEstadoId { get; set; }
}

public class AsignarResponsableRequest
{
    public int FormularioId { get; set; }
    public int UsuarioId { get; set; }
}

public class DetalleSituacionRequest
{
    public int Id { get; set; }

    [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "El nombre del menor es obligatorio")]
    [System.ComponentModel.DataAnnotations.StringLength(100, ErrorMessage = "Máximo 100 caracteres")]
    public string NombreMenor { get; set; } = string.Empty;

    [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "El DNI es obligatorio")]
    [System.ComponentModel.DataAnnotations.RegularExpression(ReglasFormulario.Dni, ErrorMessage = ReglasFormulario.DniMensaje)]
    public string? DNI { get; set; }

    [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "La fecha de nacimiento es obligatoria")]
    [FechaNacimientoMenor]
    public DateTime? FechaNacimiento { get; set; }

    [System.ComponentModel.DataAnnotations.StringLength(100, ErrorMessage = "Máximo 100 caracteres")]
    public string? Calle { get; set; }

    [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "El número es obligatorio")]
    [System.ComponentModel.DataAnnotations.RegularExpression(ReglasFormulario.Altura, ErrorMessage = ReglasFormulario.AlturaMensaje)]
    public string Altura { get; set; } = string.Empty;

    [System.ComponentModel.DataAnnotations.Required(ErrorMessage = "El código postal es obligatorio")]
    [System.ComponentModel.DataAnnotations.RegularExpression(ReglasFormulario.CodigoPostal, ErrorMessage = ReglasFormulario.CodigoPostalMensaje)]
    public string CodigoPostal { get; set; } = string.Empty;

    // DIR-01: lo que elige el buscador de direcciones. Todo opcional: una calle
    // escrita a mano no los trae y se ubica por texto.
    [System.ComponentModel.DataAnnotations.Range(-90, 90)]
    public double? Latitud { get; set; }

    [System.ComponentModel.DataAnnotations.Range(-180, 180)]
    public double? Longitud { get; set; }

    [System.ComponentModel.DataAnnotations.StringLength(150)]
    public string? Localidad { get; set; }

    [System.ComponentModel.DataAnnotations.RegularExpression(@"^\d{5}$")]
    public string? IdDepartamentoGeoref { get; set; }

    // 0 = sin asignación.
    [System.ComponentModel.DataAnnotations.Range(0, int.MaxValue)]
    public int IdUsuarioResponsable { get; set; }

    [System.ComponentModel.DataAnnotations.Range(1, int.MaxValue, ErrorMessage = "Seleccionar un estado")]
    public int IdEstado { get; set; }

    [System.ComponentModel.DataAnnotations.Range(1, int.MaxValue, ErrorMessage = "Seleccionar una prioridad")]
    public int IdPrioridad { get; set; }
}

public class ComentarioRequest
{
    public int FormularioId { get; set; }
    public int ComentarioId { get; set; }
    public string? Texto { get; set; }
}

public class VincularFamiliarRequest
{
    public int FormularioId { get; set; }
    public int OtroFormularioId { get; set; }
}
