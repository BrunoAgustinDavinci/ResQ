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
    private readonly ILogger<AccountController> _logger;
    private readonly IWebHostEnvironment _env;

    public AccountController(
        IUsuarioService usuarioService,
        EmailService emailService,
        ResQDbContext context,
        ILogger<AccountController> logger,
        IWebHostEnvironment env)
    {
        _usuarioService = usuarioService;
        _emailService = emailService;
        _context = context;
        _logger = logger;
        _env = env;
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

        if (!usuario!.EmailVerificado)
        {
            TempData["VerificarAviso"] = "Todavía no verificaste tu cuenta. Ingresá el código que te enviamos por correo.";
            return RedirectToAction(nameof(Verificar), new { email = usuario.Mail });
        }

        // Invalidar tokens MFA anteriores
        var tokensViejos = await _context.TokenAutenticacion
            .Where(t => t.IdUsuario == usuario!.Id && t.TipoToken == "MFA" && t.EsValido)
            .ToListAsync();
        tokensViejos.ForEach(t => t.EsValido = false);

        // Generar nuevo código MFA
        var codigo = new Random().Next(100000, 999999).ToString();
        _context.TokenAutenticacion.Add(new TokenAutenticacion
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

        try
        {
            await _emailService.EnviarCodigoMfaAsync(usuario.Mail, usuario.NombreCompleto, codigo);
        }
        catch (Exception ex)
        {
            // El envio no puede fallar en silencio: sin el codigo el usuario queda
            // varado en la pantalla siguiente sin manera de avanzar ni de saber por que.
            _logger.LogError(ex, "No se pudo enviar el codigo MFA a {Mail}", usuario.Mail);
            TempData["MfaAviso"] = "No pudimos enviarte el código por correo. " +
                                   "Revisá la configuración de envío o contactá al administrador.";
        }

        // En desarrollo el codigo se muestra en pantalla para poder trabajar sin
        // un servidor SMTP configurado. Nunca fuera de Development.
        if (_env.IsDevelopment())
            TempData["MfaCodigoDev"] = codigo;

        return RedirectToAction(nameof(VerificarMFA));
    }

    [HttpGet]
    public IActionResult Verificar(string? email = null)
    {
        return View(new VerificarCuentaViewModel { Email = email ?? string.Empty });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Verificar(VerificarCuentaViewModel model)
    {
        if (!ModelState.IsValid)
            return View(model);

        var usuario = await _usuarioService.GetByEmailAsync(model.Email);
        if (usuario == null)
        {
            ModelState.AddModelError(string.Empty, "No encontramos una cuenta con ese email.");
            return View(model);
        }

        if (usuario.EmailVerificado)
        {
            TempData["SuccessMessage"] = "Tu cuenta ya estaba verificada. Podés iniciar sesión.";
            return RedirectToAction(nameof(Login));
        }

        var token = await _context.TokenAutenticacion
            .Where(t => t.IdUsuario == usuario.Id && t.TipoToken == "Verificacion" && t.EsValido
                        && t.Token == model.Codigo && t.FechaExpiracion > DateTime.Now)
            .FirstOrDefaultAsync();

        if (token == null)
        {
            ModelState.AddModelError(string.Empty, "Código incorrecto o expirado.");
            return View(model);
        }

        token.EsValido = false;
        await _context.SaveChangesAsync();
        await _usuarioService.MarcarEmailVerificadoAsync(usuario.Id);

        TempData["SuccessMessage"] = "Cuenta verificada. Ya podés iniciar sesión.";
        return RedirectToAction(nameof(Login));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ReenviarVerificacion(string email)
    {
        var usuario = await _usuarioService.GetByEmailAsync(email);

        if (usuario == null)
        {
            TempData["VerificarAviso"] = "No encontramos una cuenta con ese email.";
            return RedirectToAction(nameof(Verificar), new { email });
        }

        if (usuario.EmailVerificado)
        {
            TempData["SuccessMessage"] = "Tu cuenta ya estaba verificada. Podés iniciar sesión.";
            return RedirectToAction(nameof(Login));
        }

        var tokensViejos = await _context.TokenAutenticacion
            .Where(t => t.IdUsuario == usuario.Id && t.TipoToken == "Verificacion" && t.EsValido)
            .ToListAsync();
        tokensViejos.ForEach(t => t.EsValido = false);

        var codigo = new Random().Next(100000, 999999).ToString();
        _context.TokenAutenticacion.Add(new TokenAutenticacion
        {
            IdUsuario = usuario.Id,
            Token = codigo,
            TipoToken = "Verificacion",
            FechaGeneracion = DateTime.Now,
            FechaExpiracion = DateTime.Now.AddHours(24),
            EsValido = true
        });
        await _context.SaveChangesAsync();

        try
        {
            await _emailService.EnviarCodigoVerificacionAsync(usuario.Mail, usuario.NombreCompleto, codigo);
            TempData["VerificarAviso"] = "Te reenviamos el código a tu correo.";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "No se pudo reenviar el codigo de verificacion a {Mail}", usuario.Mail);
            TempData["VerificarAviso"] = "No pudimos reenviar el código por correo. Contactá al administrador.";
        }

        if (_env.IsDevelopment())
            TempData["VerificarCodigoDev"] = codigo;

        return RedirectToAction(nameof(Verificar), new { email });
    }

    [HttpGet]
    public IActionResult VerificarMFA()
    {
        if (HttpContext.Session.GetString("MFA_UserId") == null)
            return RedirectToAction(nameof(Login));

        // TempData se consume al leerse: sin esto, un codigo mal ingresado hace
        // desaparecer tanto el aviso de error como el codigo de desarrollo.
        TempData.Keep("MfaAviso");
        TempData.Keep("MfaCodigoDev");

        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> VerificarMFA(string codigo)
    {
        var userIdStr = HttpContext.Session.GetString("MFA_UserId");
        if (userIdStr == null) return RedirectToAction(nameof(Login));

        var userId = int.Parse(userIdStr);
        var token = await _context.TokenAutenticacion
            .Where(t => t.IdUsuario == userId && t.TipoToken == "MFA" && t.EsValido
                        && t.Token == codigo && t.FechaExpiracion > DateTime.Now)
            .FirstOrDefaultAsync();

        if (token == null)
        {
            ViewBag.Error = "Código incorrecto o expirado.";
            TempData.Keep("MfaAviso");
            TempData.Keep("MfaCodigoDev");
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

        _context.LogSistema.Add(new LogSistema
        {
            IdUsuario = usuario.Id,
            Accion = "Login",
            TablaAfectada = "Usuario",
            Fecha = DateTime.Now,
            Detalle = "Inicio de sesión exitoso (MFA verificado)."
        });
        await _context.SaveChangesAsync();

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
