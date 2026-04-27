using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ResQ.Application.DTOs;
using ResQ.Application.Interfaces;
using ResQ.Infrastructure.Data;
using ResQ.Web.Models;

namespace ResQ.Web.Controllers;

[Authorize(Roles = "Admin")]
public class UsuarioController : Controller
{
    private readonly IUsuarioService _usuarioService;
    private readonly ResQDbContext _context;

    public UsuarioController(IUsuarioService usuarioService, ResQDbContext context)
    {
        _usuarioService = usuarioService;
        _context = context;
    }

    public async Task<IActionResult> Index()
    {
        var usuarios = await _usuarioService.GetAllAsync();
        var vm = usuarios.Select(u => new UsuarioListViewModel
        {
            Id = u.Id,
            NombreCompleto = u.NombreCompleto,
            Mail = u.Mail,
            NombreRol = u.NombreRol,
            FechaDeIngreso = u.FechaDeIngreso
        }).ToList();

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

        await _usuarioService.CreateAsync(dto, model.Contraseña);
        TempData["SuccessMessage"] = "Usuario creado correctamente";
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
        await _usuarioService.DeleteAsync(id);
        TempData["SuccessMessage"] = "Usuario eliminado";
        return RedirectToAction(nameof(Index));
    }

    private async Task CargarRoles(List<RolViewModel> roles)
    {
        var rolesDb = await _context.Rol.ToListAsync();
        roles.AddRange(rolesDb.Select(r => new RolViewModel { Id = r.Id, Nombre = r.Nombre }));
    }
}
