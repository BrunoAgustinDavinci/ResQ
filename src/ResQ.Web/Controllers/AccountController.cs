using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using ResQ.Application.Interfaces;
using ResQ.Application.Services;
using ResQ.Domain.Entities;
using ResQ.Infrastructure.Data;
using ResQ.Web.Models;
using System.Security.Claims;

namespace ResQ.Web.Controllers;

public class AccountController : Controller
{
    private readonly IUsuarioService _usuarioService;
    private readonly EmailService _emailService;
    private readonly ResQDbContext _context;

    public AccountController(IUsuarioService usuarioService, EmailService emailService, ResQDbContext context)
    {
        _usuarioService = usuarioService;
        _emailService = emailService;
        _context = context;
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");

        ViewData["ReturnUrl"] = returnUrl;
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;

        if (!ModelState.IsValid)
            return View(model);

        var esValido = await _usuarioService.ValidateCredentialsAsync(model.Email, model.Contraseña);

        if (!esValido)
        {
            ModelState.AddModelError(string.Empty, "Email o contraseña incorrectos");
            return View(model);
        }

        var usuario = await _usuarioService.GetByEmailAsync(model.Email);

        // Invalidar tokens MFA anteriores
        var tokensViejos = await _context.TokensAutenticacion
            .Where(t => t.IdUsuario == usuario!.Id && t.TipoToken == "MFA" && t.EsValido)
            .ToListAsync();
        tokensViejos.ForEach(t => t.EsValido = false);

        // Generar nuevo código MFA
        var codigo = new Random().Next(100000, 999999).ToString();
        _context.TokensAutenticacion.Add(new TokenAutenticacion
        {
            IdUsuario = usuario!.Id,
            Token = codigo,
            TipoToken = "MFA",
            FechaGeneracion = DateTime.Now,
            FechaExpiracion = DateTime.Now.AddMinutes(10),
            EsValido = true
        });
        await _context.SaveChangesAsync();

        // Guardar datos temporales en sesión para usarlos en VerificarMFA
        HttpContext.Session.SetString("MFA_UserId", usuario.Id.ToString());
        HttpContext.Session.SetString("MFA_RecordarMe", model.RecordarMe.ToString());
        HttpContext.Session.SetString("MFA_ReturnUrl", returnUrl ?? "");

        try { await _emailService.EnviarCodigoMfaAsync(usuario.Mail, usuario.NombreCompleto, codigo); }
        catch { /* si falla el mail, igual mostramos la pantalla */ }

        return RedirectToAction(nameof(VerificarMFA));
    }

    [HttpGet]
    public IActionResult VerificarMFA()
    {
        if (HttpContext.Session.GetString("MFA_UserId") == null)
            return RedirectToAction(nameof(Login));
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> VerificarMFA(string codigo)
    {
        var userIdStr = HttpContext.Session.GetString("MFA_UserId");
        if (userIdStr == null) return RedirectToAction(nameof(Login));

        var userId = int.Parse(userIdStr);
        var token = await _context.TokensAutenticacion
            .Where(t => t.IdUsuario == userId && t.TipoToken == "MFA" && t.EsValido
                        && t.Token == codigo && t.FechaExpiracion > DateTime.Now)
            .FirstOrDefaultAsync();

        if (token == null)
        {
            ViewBag.Error = "Código incorrecto o expirado.";
            return View();
        }

        token.EsValido = false;
        await _context.SaveChangesAsync();

        var usuario = await _usuarioService.GetByIdAsync(userId);
        var recordarMe = bool.Parse(HttpContext.Session.GetString("MFA_RecordarMe") ?? "false");
        var returnUrl = HttpContext.Session.GetString("MFA_ReturnUrl");

        HttpContext.Session.Remove("MFA_UserId");
        HttpContext.Session.Remove("MFA_RecordarMe");
        HttpContext.Session.Remove("MFA_ReturnUrl");

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, usuario!.Id.ToString()),
            new(ClaimTypes.Name, usuario.NombreCompleto),
            new(ClaimTypes.Email, usuario.Mail),
            new(ClaimTypes.Role, usuario.NombreRol)
        };

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        var principal = new ClaimsPrincipal(identity);

        var authProps = new AuthenticationProperties
        {
            IsPersistent = recordarMe,
            ExpiresUtc = DateTimeOffset.UtcNow.AddDays(7)
        };

        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal, authProps);

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);

        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    public IActionResult AccessDenied() => View();

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Login");
    }
}
