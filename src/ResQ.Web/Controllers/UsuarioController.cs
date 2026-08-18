using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ResQ.Application.DTOs;
using ResQ.Application.Interfaces;
using ResQ.Application.Services;
using ResQ.Domain.Common;
using ResQ.Domain.Entities;
using ResQ.Infrastructure.Data;
using ResQ.Web.Models;
using System.Security.Claims;

namespace ResQ.Web.Controllers;

[Authorize(Roles = RolesSistema.Administrador)]
public class UsuarioController : Controller
{
    private readonly IUsuarioService _usuarioService;
    private readonly ResQDbContext _context;
    private readonly EmailService _emailService;

    public UsuarioController(IUsuarioService usuarioService, ResQDbContext context, EmailService emailService)
    {
        _usuarioService = usuarioService;
        _context = context;
        _emailService = emailService;
    }

    private const int PageSize = 10;

    public async Task<IActionResult> Index(int page = 1)
    {
        var todos = await _usuarioService.GetAllAsync();
        var total = todos.Count();
        var vm = todos
            .Skip((page - 1) * PageSize)
            .Take(PageSize)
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

        // Generar código de verificación de 6 dígitos y guardarlo
        var codigo = new Random().Next(100000, 999999).ToString();
        _context.TokenAutenticacion.Add(new TokenAutenticacion
        {
            IdUsuario = usuarioCreado.Id,
            Token = codigo,
            TipoToken = "Verificacion",
            FechaGeneracion = DateTime.Now,
            FechaExpiracion = DateTime.Now.AddHours(24),
            EsValido = true
        });
        await _context.SaveChangesAsync();

        // Enviar mail (no bloqueante: si falla el mail, igual se crea el usuario)
        try
        {
            await _emailService.EnviarCodigoVerificacionAsync(model.Mail, model.Nombre, codigo);
        }
        catch { /* log silencioso — el admin puede reenviar */ }

        TempData["SuccessMessage"] = $"Usuario creado. Se envió un código de verificación a {model.Mail}.";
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
            int usuarioActualId = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier) ?? "1");
            _context.LogSistema.Add(new LogSistema
            {
                IdUsuario = usuarioActualId,
                Accion = "EliminarUsuario",
                TablaAfectada = "Usuario",
                Fecha = DateTime.Now,
                Detalle = $"Se eliminó a {aEliminar.NombreCompleto} ({aEliminar.Mail})."
            });
            await _context.SaveChangesAsync();
        }

        TempData["SuccessMessage"] = "Usuario eliminado";
        return RedirectToAction(nameof(Index));
    }

    private async Task CargarRoles(List<RolViewModel> roles)
    {
        var rolesDb = await _context.Rol.ToListAsync();
        roles.AddRange(rolesDb.Select(r => new RolViewModel { Id = r.Id, Nombre = r.Nombre }));
    }
}
