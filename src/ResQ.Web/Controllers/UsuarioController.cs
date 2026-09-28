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

    private const int PageSize = 10;

    public async Task<IActionResult> Index(int page = 1)
    {
        if (page < 1) page = 1;

        var (usuarios, total) = await _usuarioService.GetPaginadoAsync(page, PageSize);
        var vm = usuarios
            .Select(u => new UsuarioListViewModel
            {
                Id = u.Id,
                NombreCompleto = u.NombreCompleto,
                Mail = u.Mail,
                NombreRol = u.NombreRol,
                FechaDeIngreso = u.FechaDeIngreso
            }).ToList();

        ViewBag.PaginaActual = page;
        ViewBag.TotalPaginas = (int)Math.Ceiling(total / (double)PageSize);

        return View(vm);
    }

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
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(int id)
    {
        var usuario = await _usuarioService.GetByIdAsync(id);
        if (usuario == null) return NotFound();

        var vm = new UsuarioEditViewModel
        {
            Id = usuario.Id,
            Nombre = usuario.Nombre,
            Apellido = usuario.Apellido,
            Mail = usuario.Mail,
            IdRol = usuario.IdRol
        };
        await CargarRoles(vm.Roles);
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(UsuarioEditViewModel model)
    {
        if (!ModelState.IsValid)
        {
            await CargarRoles(model.Roles);
            return View(model);
        }

        var dto = new UsuarioDto
        {
            Id = model.Id,
            Nombre = model.Nombre,
            Apellido = model.Apellido,
            Mail = model.Mail,
            IdRol = model.IdRol
        };

        await _usuarioService.UpdateAsync(dto);
        TempData["SuccessMessage"] = "Usuario actualizado correctamente";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(int id)
    {
        var aEliminar = await _usuarioService.GetByIdAsync(id);
        var (exito, motivo) = await _usuarioService.DeleteAsync(id);

        if (!exito)
        {
            TempData["ErrorMessage"] = motivo;
            return RedirectToAction(nameof(Index));
        }

        if (aEliminar != null)
        {
            int usuarioActualId = int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var actual) ? actual : 1;
            await _auditoriaService.RegistrarAsync(
                usuarioActualId, "EliminarUsuario", "Usuario",
                $"Se eliminó a {aEliminar.NombreCompleto} ({aEliminar.Mail}).");
        }

        TempData["SuccessMessage"] = "Usuario eliminado";
        return RedirectToAction(nameof(Index));
    }

    private async Task CargarRoles(List<RolViewModel> roles)
    {
        var rolesDisponibles = await _usuarioService.GetRolesAsync();
        roles.AddRange(rolesDisponibles.Select(r => new RolViewModel { Id = r.Id, Nombre = r.Nombre }));
    }
}
