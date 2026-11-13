using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using ResQ.Application.Interfaces;
using ResQ.Application.Services;
using ResQ.Web.Models;
using ResQ.Web.Servicios;
using System.Security.Claims;

namespace ResQ.Web.Controllers;

public class AccountController : Controller
{
    private readonly IUsuarioService _usuarioService;
    private readonly ITokenAutenticacionService _tokenService;
    private readonly IAuditoriaService _auditoriaService;
    private readonly EmailService _emailService;
    private readonly ILogger<AccountController> _logger;
    private readonly IWebHostEnvironment _env;

    public AccountController(
        IUsuarioService usuarioService,
        ITokenAutenticacionService tokenService,
        IAuditoriaService auditoriaService,
        EmailService emailService,
        ILogger<AccountController> logger,
        IWebHostEnvironment env)
    {
        _usuarioService = usuarioService;
        _tokenService = tokenService;
        _auditoriaService = auditoriaService;
        _emailService = emailService;
        _logger = logger;
        _env = env;
    }

    [HttpGet]
    public IActionResult Login(string? returnUrl = null)
    {
        if (User.Identity?.IsAuthenticated == true)
            return RedirectToAction("Index", "Home");

        ViewData["ReturnUrl"] = returnUrl;
        if (Request.Cookies.ContainsKey("resq_sesion_desplazada"))
        {
            ViewData["SesionDesplazada"] = true;
            Response.Cookies.Delete("resq_sesion_desplazada");
        }
        return View();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Login(LoginViewModel model, string? returnUrl = null)
    {
        ViewData["ReturnUrl"] = returnUrl;

        if (!ModelState.IsValid)
            return View(model);

        // SEG-01: con la cuenta bloqueada ni se mira la contraseña.
        var (bloqueada, bloqueadoHasta) = await _usuarioService.EstadoBloqueoAsync(model.Email);
        if (bloqueada)
        {
            var minutos = Math.Max(1, (int)Math.Ceiling((bloqueadoHasta!.Value - DateTime.Now).TotalMinutes));
            ModelState.AddModelError(string.Empty,
                $"Cuenta bloqueada por intentos fallidos. Reintentar en {minutos} minuto(s) " +
                "o restablecer la contraseña.");
            return View(model);
        }

        var esValido = await _usuarioService.ValidateCredentialsAsync(model.Email, model.Contraseña);

        if (!esValido)
        {
            await _usuarioService.RegistrarIntentoFallidoAsync(model.Email);

            // Mismo mensaje siempre: decir "la cuenta quedo bloqueada" confirmaria
            // que ese mail existe en el sistema.
            ModelState.AddModelError(string.Empty, "Email o contraseña incorrectos");
            return View(model);
        }

        await _usuarioService.ReiniciarIntentosAsync(model.Email);

        var usuario = await _usuarioService.GetByEmailAsync(model.Email);

        if (!usuario!.EmailVerificado)
        {
            TempData["VerificarAviso"] = "Cuenta sin verificar. Ingresar el código enviado por correo.";
            return RedirectToAction(nameof(Verificar), new { email = usuario.Mail });
        }

        var codigo = await _tokenService.GenerarCodigoMfaAsync(usuario.Id);
        GuardarVencimientoMfa();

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
            TempData["MfaAviso"] = "No se pudo enviar el código por correo. " +
                                   "Revisar la configuración de envío o contactar al administrador.";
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
            ModelState.AddModelError(string.Empty, "No existe una cuenta con ese email.");
            return View(model);
        }

        if (usuario.EmailVerificado)
        {
            TempData["SuccessMessage"] = "Cuenta ya verificada. Se puede iniciar sesión.";
            return RedirectToAction(nameof(Login));
        }

        // Mismo bloqueo que el login: sin límite se podrían probar los 900.000 códigos.
        var (bloqueada, hasta) = await _usuarioService.EstadoBloqueoAsync(usuario.Mail);
        if (bloqueada)
        {
            var minutos = Math.Max(1, (int)Math.Ceiling((hasta!.Value - DateTime.Now).TotalMinutes));
            ModelState.AddModelError(string.Empty, $"Demasiados intentos. Reintentar en {minutos} minuto(s).");
            return View(model);
        }

        if (!await _tokenService.ConsumirCodigoVerificacionAsync(usuario.Id, model.Codigo))
        {
            await _usuarioService.RegistrarIntentoFallidoAsync(usuario.Mail);
            ModelState.AddModelError(string.Empty, "Código incorrecto o expirado.");
            return View(model);
        }

        await _usuarioService.ReiniciarIntentosAsync(usuario.Mail);
        await _usuarioService.MarcarEmailVerificadoAsync(usuario.Id);

        // Cuenta nueva: el codigo del mail ya probo la identidad, asi que sigue
        // directo la contraseña propia y se entra (sin pedir otro codigo en el login).
        if (usuario.DebeCambiarContrasena)
        {
            HttpContext.Session.SetString("PWD_UserId", usuario.Id.ToString());
            HttpContext.Session.SetString("PWD_RecordarMe", false.ToString());
            HttpContext.Session.SetString("PWD_ReturnUrl", "");
            return RedirectToAction(nameof(CambiarContrasenaObligatoria));
        }

        TempData["SuccessMessage"] = "Cuenta verificada. Ya se puede iniciar sesión.";
        return RedirectToAction(nameof(Login));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ReenviarVerificacion(string email)
    {
        var usuario = await _usuarioService.GetByEmailAsync(email);

        if (usuario == null)
        {
            TempData["VerificarAviso"] = "No existe una cuenta con ese email.";
            return RedirectToAction(nameof(Verificar), new { email });
        }

        if (usuario.EmailVerificado)
        {
            TempData["SuccessMessage"] = "Cuenta ya verificada. Se puede iniciar sesión.";
            return RedirectToAction(nameof(Login));
        }

        var codigo = await _tokenService.GenerarCodigoVerificacionAsync(usuario.Id);

        try
        {
            await _emailService.EnviarCodigoVerificacionAsync(usuario.Mail, usuario.NombreCompleto, codigo);
            TempData["VerificarAviso"] = "Código reenviado al correo.";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "No se pudo reenviar el codigo de verificacion a {Mail}", usuario.Mail);
            TempData["VerificarAviso"] = "No se pudo reenviar el código por correo. Contactar al administrador.";
        }

        if (_env.IsDevelopment())
            TempData["VerificarCodigoDev"] = codigo;

        return RedirectToAction(nameof(Verificar), new { email });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ReenviarMFA()
    {
        var userIdStr = HttpContext.Session.GetString("MFA_UserId");
        if (userIdStr == null) return RedirectToAction(nameof(Login));

        var usuario = await _usuarioService.GetByIdAsync(int.Parse(userIdStr));
        if (usuario == null) return RedirectToAction(nameof(Login));

        var codigo = await _tokenService.GenerarCodigoMfaAsync(usuario.Id);
        GuardarVencimientoMfa();

        try
        {
            await _emailService.EnviarCodigoMfaAsync(usuario.Mail, usuario.NombreCompleto, codigo);
            TempData["MfaInfo"] = "Código reenviado al correo.";
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "No se pudo reenviar el codigo MFA a {Mail}", usuario.Mail);
            TempData["MfaAviso"] = "No se pudo reenviar el código por correo. Contactar al administrador.";
        }

        if (_env.IsDevelopment())
            TempData["MfaCodigoDev"] = codigo;

        return RedirectToAction(nameof(VerificarMFA));
    }

    // La pantalla del codigo muestra la cuenta regresiva con este vencimiento.
    private void GuardarVencimientoMfa() =>
        HttpContext.Session.SetString("MFA_Vence", DateTime.Now.Add(TokenAutenticacionService.VigenciaMfa).Ticks.ToString());

    [HttpGet]
    public IActionResult VerificarMFA()
    {
        if (HttpContext.Session.GetString("MFA_UserId") == null)
            return RedirectToAction(nameof(Login));

        // Los avisos se ven una sola vez (al volver o recargar desaparecen). Solo
        // el codigo de desarrollo se conserva, para que no se pierda tras un error.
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

        if (!await _tokenService.ConsumirCodigoMfaAsync(userId, codigo))
        {
            ViewBag.Error = "Código incorrecto o expirado.";
            TempData.Keep("MfaCodigoDev");
            return View();
        }

        var usuario = await _usuarioService.GetByIdAsync(userId);
        var recordarMe = bool.Parse(HttpContext.Session.GetString("MFA_RecordarMe") ?? "false");
        var returnUrl = HttpContext.Session.GetString("MFA_ReturnUrl");

        HttpContext.Session.Remove("MFA_UserId");
        HttpContext.Session.Remove("MFA_RecordarMe");
        HttpContext.Session.Remove("MFA_ReturnUrl");

        // PWD-01: la identidad ya se probó con MFA, pero falta el paso pendiente
        // de elegir una contraseña propia antes de entrar.
        if (usuario!.DebeCambiarContrasena)
        {
            HttpContext.Session.SetString("PWD_UserId", usuario.Id.ToString());
            HttpContext.Session.SetString("PWD_RecordarMe", recordarMe.ToString());
            HttpContext.Session.SetString("PWD_ReturnUrl", returnUrl ?? "");
            return RedirectToAction(nameof(CambiarContrasenaObligatoria));
        }

        return await CompletarLoginAsync(usuario, recordarMe, returnUrl);
    }

    [HttpGet]
    public IActionResult CambiarContrasenaObligatoria()
    {
        if (HttpContext.Session.GetString("PWD_UserId") == null)
            return RedirectToAction(nameof(Login));

        return View(new CambiarContrasenaObligatoriaViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CambiarContrasenaObligatoria(CambiarContrasenaObligatoriaViewModel model)
    {
        var userIdStr = HttpContext.Session.GetString("PWD_UserId");
        if (userIdStr == null) return RedirectToAction(nameof(Login));

        if (!ModelState.IsValid) return View(model);

        var userId = int.Parse(userIdStr);
        var (exito, motivo) = await _usuarioService.CambiarContrasenaAsync(userId, model.Contrasena);
        if (!exito)
        {
            ModelState.AddModelError(string.Empty, motivo ?? "No se pudo cambiar la contraseña.");
            return View(model);
        }

        var usuario = await _usuarioService.GetByIdAsync(userId);
        var recordarMe = bool.Parse(HttpContext.Session.GetString("PWD_RecordarMe") ?? "false");
        var returnUrl = HttpContext.Session.GetString("PWD_ReturnUrl");

        HttpContext.Session.Remove("PWD_UserId");
        HttpContext.Session.Remove("PWD_RecordarMe");
        HttpContext.Session.Remove("PWD_ReturnUrl");

        await _auditoriaService.RegistrarAsync(userId, "Restablecer", "Usuario", "Contraseña elegida en el primer login");

        return await CompletarLoginAsync(usuario!, recordarMe, returnUrl);
    }

    private async Task<IActionResult> CompletarLoginAsync(ResQ.Application.DTOs.UsuarioDto usuario, bool recordarMe, string? returnUrl)
    {
        var principal = IdentidadUsuario.Crear(usuario, sesionNueva: true);

        var authProps = new AuthenticationProperties
        {
            // Sin "Recordarme" la cookie muere al cerrar el navegador/app y vence a los 30 min sin actividad.
            IsPersistent = recordarMe,
            ExpiresUtc = DateTimeOffset.UtcNow.Add(recordarMe ? TimeSpan.FromDays(7) : TimeSpan.FromMinutes(30))
        };

        await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, principal, authProps);

        await _auditoriaService.RegistrarAsync(
            usuario.Id, "Login", "Usuario", "Inicio de sesión exitoso.");

        if (!string.IsNullOrEmpty(returnUrl) && Url.IsLocalUrl(returnUrl))
            return Redirect(returnUrl);

        return RedirectToAction("Index", "Home");
    }

    [HttpGet]
    // ---------------------------------------------------------------
    // SEG-02: restablecer la contraseña con un codigo enviado por mail
    // ---------------------------------------------------------------
    [HttpGet]
    public IActionResult OlvideContrasena() => View(new OlvideContrasenaViewModel());

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> OlvideContrasena(OlvideContrasenaViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var usuario = await _usuarioService.GetByEmailAsync(model.Email);
        if (usuario != null)
        {
            var codigo = await _tokenService.GenerarCodigoRecuperacionAsync(usuario.Id);
            try
            {
                await _emailService.EnviarCodigoRecuperacionAsync(usuario.Mail, usuario.NombreCompleto, codigo);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "No se pudo enviar el codigo de recuperacion a {Mail}", usuario.Mail);
            }

            if (_env.IsDevelopment()) TempData["RecuperacionCodigoDev"] = codigo;
        }

        // La respuesta es siempre la misma exista o no el mail: si cambiara,
        // serviria para averiguar que cuentas estan registradas.
        TempData["RecuperacionAviso"] = "Si el email está registrado, se envió un código para restablecer la contraseña.";
        return RedirectToAction(nameof(RestablecerContrasena), new { email = model.Email });
    }

    [HttpGet]
    public IActionResult RestablecerContrasena(string? email = null) =>
        View(new RestablecerContrasenaViewModel { Email = email ?? string.Empty });

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RestablecerContrasena(RestablecerContrasenaViewModel model)
    {
        if (!ModelState.IsValid) return View(model);

        var usuario = await _usuarioService.GetByEmailAsync(model.Email);
        // Codigo invalido y mail inexistente dan el mismo error, por lo mismo de arriba.
        if (usuario == null || !await _tokenService.ConsumirCodigoRecuperacionAsync(usuario.Id, model.Codigo))
        {
            ModelState.AddModelError(string.Empty, "El código no es válido o ya venció.");
            return View(model);
        }

        var (exito, motivo) = await _usuarioService.CambiarContrasenaAsync(usuario.Id, model.Contrasena);
        if (!exito)
        {
            ModelState.AddModelError(string.Empty, motivo ?? "No se pudo cambiar la contraseña.");
            return View(model);
        }

        await _auditoriaService.RegistrarAsync(usuario.Id, "Restablecer", "Usuario", "Contraseña restablecida por código");
        TempData["LoginAviso"] = "Contraseña actualizada. Ya se puede iniciar sesión.";
        return RedirectToAction(nameof(Login));
    }

    public IActionResult AccessDenied() => View();

    /// <summary>La pagina la abre el script del layout tras 30 minutos sin tocar nada.</summary>
    [HttpGet]
    public async Task<IActionResult> SesionExpirada()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        TempData["SesionInactiva"] = true;
        return RedirectToAction("Login");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return RedirectToAction("Login");
    }
}
