using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ResQ.Application.DTOs;
using ResQ.Application.Interfaces;
using ResQ.Application.Services;
using ResQ.Domain.Common;
using ResQ.Web.Models;
using System.Security.Claims;

namespace ResQ.Web.Controllers;

[Authorize(Roles = RolesSistema.Administrador)]
public class UsuarioController : Controller
{
    private readonly IUsuarioService _usuarioService;
    private readonly ITokenAutenticacionService _tokenService;
    private readonly IAuditoriaService _auditoriaService;
    private readonly EmailService _emailService;
    private readonly ILogger<UsuarioController> _logger;

    public UsuarioController(
        IUsuarioService usuarioService,
        ITokenAutenticacionService tokenService,
        IAuditoriaService auditoriaService,
        EmailService emailService,
        ILogger<UsuarioController> logger)
    {
        _usuarioService = usuarioService;
        _tokenService = tokenService;
        _auditoriaService = auditoriaService;
        _emailService = emailService;
        _logger = logger;
    }

    /// <summary>
    /// El listado vive en la solapa Usuarias del ABM. Esta ruta queda por si
    /// alguien la tiene guardada, y es adonde vuelven Cancelar y los guardados:
    /// la pantalla vieja no tenia la barra de solapas.
    /// </summary>
    public IActionResult Index() => VolverAlAbm();

    private IActionResult VolverAlAbm() =>
        RedirectToAction("Index", "Administracion", new { tab = "usuarias" });

    [HttpGet]
    public async Task<IActionResult> Create()
    {
        var vm = new UsuarioCreateViewModel();
        await CargarRoles(vm.Roles);
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(UsuarioCreateViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await CargarRoles(model.Roles);
            return View(model);
        }

        if (await _usuarioService.MailEnUsoAsync(model.Mail))
        {
            ModelState.AddModelError(nameof(model.Mail), "Ya existe un usuario con ese email.");
            await CargarRoles(model.Roles);
            return View(model);
        }

        var dto = new UsuarioDto
        {
            Nombre = model.Nombre,
            Apellido = model.Apellido,
            Mail = model.Mail,
            IdRol = model.IdRol
        };

        var usuarioCreado = await _usuarioService.CreateAsync(dto, model.Contraseña);

        var codigo = await _tokenService.GenerarCodigoVerificacionAsync(usuarioCreado.Id);

        // El envío no bloquea la creación: si el correo falla, el usuario ya
        // existe y el admin puede reenviar el código desde la pantalla de
        // verificación. Pero el fallo se registra en el log, no se traga.
        try
        {
            await _emailService.EnviarCodigoVerificacionAsync(model.Mail, model.Nombre, codigo);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "No se pudo enviar el codigo de verificacion a {Mail}", model.Mail);
        }

        TempData["SuccessMessage"] = $"Usuario creado. Se envió un código de verificación a {model.Mail}. " +
            "Va a tener que elegir su propia contraseña en el primer inicio de sesión.";
        return VolverAlAbm();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(UsuarioEditViewModel model)
    {
        if (!ModelState.IsValid)
        {
            TempData["ErrorMessage"] = ModelState.Values.SelectMany(v => v.Errors).First().ErrorMessage;
            return VolverAlAbm();
        }

        if (await _usuarioService.MailEnUsoAsync(model.Mail, model.Id))
        {
            TempData["ErrorMessage"] = "Ya existe un usuario con ese email.";
            return VolverAlAbm();
        }

        var dto = new UsuarioDto
        {
            Id = model.Id,
            Nombre = model.Nombre,
            Apellido = model.Apellido,
            Mail = model.Mail,
            IdRol = model.IdRol
        };

        var anterior = await _usuarioService.GetByIdAsync(model.Id);
        await _usuarioService.UpdateAsync(dto);

        if (anterior != null && !string.Equals(anterior.Mail, model.Mail, StringComparison.OrdinalIgnoreCase))
        {
            var codigo = await _tokenService.GenerarCodigoVerificacionAsync(model.Id);
            try { await _emailService.EnviarCodigoVerificacionAsync(model.Mail, model.Nombre, codigo); }
            catch (Exception ex) { _logger.LogError(ex, "No se pudo enviar el codigo de verificacion a {Mail}", model.Mail); }
            TempData["SuccessMessage"] = $"Usuario actualizado. Se envió un código de verificación a {model.Mail}.";
            return VolverAlAbm();
        }

        TempData["SuccessMessage"] = "Usuario actualizado correctamente";
        return VolverAlAbm();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        int usuarioActualId = int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var actual) ? actual : 1;
        if (id == usuarioActualId)
        {
            TempData["ErrorMessage"] = "No se puede eliminar el propio usuario.";
            return VolverAlAbm();
        }

        var aEliminar = await _usuarioService.GetByIdAsync(id);
        var (exito, motivo) = await _usuarioService.DeleteAsync(id, usuarioActualId);

        if (!exito)
        {
            TempData["ErrorMessage"] = motivo;
            return VolverAlAbm();
        }

        if (aEliminar != null)
        {
            await _auditoriaService.RegistrarAsync(
                usuarioActualId, "EliminarUsuario", "Usuario",
                $"Se eliminó a {aEliminar.NombreCompleto} ({aEliminar.Mail}).");
        }

        TempData["SuccessMessage"] = "Usuario eliminado";
        return VolverAlAbm();
    }

    private async Task CargarRoles(List<RolViewModel> roles)
    {
        var rolesDisponibles = await _usuarioService.GetRolesAsync();
        roles.AddRange(rolesDisponibles.Select(r => new RolViewModel { Id = r.Id, Nombre = r.Nombre }));
    }
}
