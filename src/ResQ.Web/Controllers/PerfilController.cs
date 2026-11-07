using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ResQ.Application.Interfaces;
using ResQ.Domain.Common;
using ResQ.Web.Models;
using ResQ.Web.Servicios;
using System.Security.Claims;

namespace ResQ.Web.Controllers;

/// <summary>
/// Datos que el propio usuario puede cambiar de su cuenta. No se toca el rol:
/// eso sigue siendo del ABM, que es solo para administradores.
/// </summary>
[Authorize]
public class PerfilController : Controller
{
    private static readonly string[] ExtensionesFoto = { ".jpg", ".jpeg", ".png", ".gif", ".webp" };
    private const long TamanoMaximoFoto = 2 * 1024 * 1024; // 2 MB
    private const string CarpetaFotos = "perfiles";

    private readonly IUsuarioService _usuarioService;
    private readonly IAuditoriaService _auditoriaService;
    private readonly INotificacionService _notificacionService;
    private readonly IWebHostEnvironment _entorno;
    private readonly ILogger<PerfilController> _logger;

    public PerfilController(
        IUsuarioService usuarioService,
        IAuditoriaService auditoriaService,
        INotificacionService notificacionService,
        IWebHostEnvironment entorno,
        ILogger<PerfilController> logger)
    {
        _usuarioService = usuarioService;
        _auditoriaService = auditoriaService;
        _notificacionService = notificacionService;
        _entorno = entorno;
        _logger = logger;
    }

    private int UsuarioActualId =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : 0;

    /// <summary>
    /// El email es la identidad con la que se inicia sesion; una operadora no
    /// puede cambiarselo sola. Solo administracion y supervision pueden.
    /// </summary>
    private bool PuedeEditarMail => User.IsInRole(RolesSistema.Administrador) || User.IsInRole(RolesSistema.Supervisor);

    public async Task<IActionResult> Index()
    {
        var usuario = await _usuarioService.GetByIdAsync(UsuarioActualId);
        if (usuario == null) return NotFound();

        var preferencias = await _notificacionService.GetPreferenciasAsync(UsuarioActualId);

        return View(new PerfilViewModel
        {
            NotificarPorMail = preferencias.PorMail,
            NotificarEnApp = preferencias.EnApp,
            Nombre = usuario.Nombre,
            Apellido = usuario.Apellido,
            Mail = usuario.Mail,
            FotoPerfil = usuario.FotoPerfil,
            NombreRol = usuario.NombreRol,
            EmailVerificado = usuario.EmailVerificado,
            FechaDeIngreso = usuario.FechaDeIngreso,
            PuedeEditarMail = PuedeEditarMail
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Index(PerfilViewModel model)
    {
        var usuario = await _usuarioService.GetByIdAsync(UsuarioActualId);
        if (usuario == null) return NotFound();

        // Datos que la vista muestra pero el usuario no edita: se recargan siempre,
        // asi un POST invalido no los pierde ni permite falsearlos desde el form.
        model.FotoPerfil = usuario.FotoPerfil;
        model.NombreRol = usuario.NombreRol;
        model.EmailVerificado = usuario.EmailVerificado;
        model.FechaDeIngreso = usuario.FechaDeIngreso;
        model.PuedeEditarMail = PuedeEditarMail;

        // Se descarta cualquier mail que haya llegado en el pedido si el rol no
        // puede cambiarlo, antes de validar: ocultar el campo en la vista no
        // alcanza, un POST armado a mano podria mandarlo igual.
        if (!PuedeEditarMail) model.Mail = usuario.Mail;

        if (!ModelState.IsValid) return View(model);

        string? rutaFoto = null;
        if (model.Foto is { Length: > 0 })
        {
            var extension = Path.GetExtension(model.Foto.FileName).ToLowerInvariant();

            if (!ExtensionesFoto.Contains(extension))
            {
                ModelState.AddModelError(nameof(model.Foto),
                    "Formato no permitido. Formatos válidos: JPG, PNG, GIF o WEBP.");
                return View(model);
            }

            if (model.Foto.Length > TamanoMaximoFoto)
            {
                ModelState.AddModelError(nameof(model.Foto), "La imagen supera los 2 MB.");
                return View(model);
            }

            try
            {
                rutaFoto = await GuardarFotoAsync(model.Foto, extension);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error al guardar la foto de perfil del usuario {Id}", UsuarioActualId);
                ModelState.AddModelError(nameof(model.Foto), "No se pudo guardar la imagen.");
                return View(model);
            }
        }

        // NOT-01: apagar los dos medios de aviso no esta permitido; se valida antes
        // de tocar el perfil para no guardar a medias.
        var preferencias = await _notificacionService.GuardarPreferenciasAsync(UsuarioActualId,
            new ResQ.Application.DTOs.PreferenciasNotificacionDto
            {
                PorMail = model.NotificarPorMail,
                EnApp = model.NotificarEnApp
            });

        if (!preferencias.Exito)
        {
            ModelState.AddModelError(string.Empty, preferencias.Motivo!);
            return View(model);
        }

        var (exito, motivo) = await _usuarioService.ActualizarPerfilAsync(
            UsuarioActualId, model.Nombre, model.Apellido, model.Mail, rutaFoto);

        if (!exito)
        {
            ModelState.AddModelError(string.Empty, motivo ?? "No se pudo guardar el perfil.");
            return View(model);
        }

        await _auditoriaService.RegistrarAsync(UsuarioActualId, "Actualizar", "Usuario", "Edicion del propio perfil");

        // El nombre del menu sale de la cookie de sesion: se rehace con los datos
        // nuevos (conservando si la sesion era persistente y cuando vence) para que
        // el cambio se vea en el momento y no recien al volver a iniciar sesion.
        var actualizado = await _usuarioService.GetByIdAsync(UsuarioActualId);
        if (actualizado is not null)
        {
            var sesion = await HttpContext.AuthenticateAsync(CookieAuthenticationDefaults.AuthenticationScheme);
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
                IdentidadUsuario.Crear(actualizado), sesion.Properties ?? new AuthenticationProperties());
        }

        TempData["SuccessMessage"] = usuario.Mail.Equals(model.Mail, StringComparison.OrdinalIgnoreCase)
            ? "Perfil actualizado."
            : "Perfil actualizado. Al cambiar el email hay que volver a verificarlo.";

        return RedirectToAction(nameof(Index));
    }

    /// <summary>
    /// Guarda la imagen en wwwroot con un nombre derivado del id del usuario, para
    /// que el nombre que mando el navegador no participe de la ruta en disco.
    /// </summary>
    private async Task<string> GuardarFotoAsync(IFormFile foto, string extension)
    {
        var carpeta = Path.Combine(_entorno.WebRootPath, CarpetaFotos);
        Directory.CreateDirectory(carpeta);

        var nombreArchivo = $"u{UsuarioActualId}-{DateTime.Now:yyyyMMddHHmmss}{extension}";
        var destino = Path.Combine(carpeta, nombreArchivo);

        await using (var archivo = System.IO.File.Create(destino))
        {
            await foto.CopyToAsync(archivo);
        }

        return $"/{CarpetaFotos}/{nombreArchivo}";
    }
}
