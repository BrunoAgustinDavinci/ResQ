using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Caching.Memory;
using ResQ.Application.DTOs;
using ResQ.Application.Interfaces;
using ResQ.Web.Models;

namespace ResQ.Web.Controllers;

/// <summary>
/// FORM-EXT: pagina publica (sin login) para que terceros manden un caso. Lo
/// unico que hace es dejar un pedido pendiente en la tabla de staging: nunca
/// toca los casos reales.
/// </summary>
[AllowAnonymous]
public class CasoExternoController : Controller
{
    public const int MaxEnviosPorHora = 3;

    private readonly IFormularioExternoService _service;
    private readonly ICatalogoService _catalogo;
    private readonly IMemoryCache _cache;
    private readonly IHttpClientFactory _http;
    private readonly IConfiguration _config;
    private readonly ILogger<CasoExternoController> _logger;

    public CasoExternoController(IFormularioExternoService service, ICatalogoService catalogo, IMemoryCache cache,
        IHttpClientFactory http, IConfiguration config, ILogger<CasoExternoController> logger)
    {
        _service = service;
        _catalogo = catalogo;
        _cache = cache;
        _http = http;
        _config = config;
        _logger = logger;
    }

    [HttpGet]
    public async Task<IActionResult> Nuevo()
    {
        var model = new CasoExternoViewModel();
        await CargarListas(model);
        return View(model);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Nuevo(CasoExternoViewModel model)
    {
        // Honeypot: un bot lo completa. Se responde "recibido" como si nada para
        // no darle pistas de que fue detectado.
        if (!string.IsNullOrWhiteSpace(model.Sitio)) return RedirectToAction(nameof(Recibido));

        if (ModelState.IsValid && !await PasaCaptchaAsync())
            ModelState.AddModelError(string.Empty, "No se pudo verificar que el envío lo hace una persona. Volver a intentar.");

        if (!ModelState.IsValid)
        {
            await CargarListas(model);
            return View(model);
        }

        // Pasado el limite tambien se responde "recibido" sin guardar.
        var ip = HttpContext.Connection.RemoteIpAddress?.ToString() ?? "desconocida";
        if (!ReservarEnvio(ip, model.MailSolicitante)) return RedirectToAction(nameof(Recibido));

        var resultado = await _service.EnviarAsync(new FormularioExternoDto
        {
            NombreSolicitante = model.NombreSolicitante.Trim(),
            MailSolicitante = model.MailSolicitante.Trim(),
            TelefonoSolicitante = model.TelefonoSolicitante.Trim(),
            NombreMenor = model.NombreMenor.Trim(),
            DNI = model.DNI?.Trim(),
            FechaNacimiento = model.FechaNacimiento,
            // La edad se calcula aca: lo que mande el navegador no se toma.
            Edad = model.FechaNacimiento is DateTime nacimiento ? EdadA(nacimiento) : null,
            Calle = model.Calle?.Trim(),
            Altura = model.Altura.Trim(),
            CodigoPostal = model.CodigoPostal.Trim().ToUpperInvariant(),
            Comentarios = model.Comentarios?.Trim(),
            MesaArticulacion = model.RequiereMesaArticulacion,
            EntidadId = model.EntidadId,
            Criterios = model.CriteriosSeleccionados
        });

        if (!resultado.Exito)
        {
            ModelState.AddModelError(string.Empty, resultado.Motivo ?? "No se pudo enviar el pedido.");
            await CargarListas(model);
            return View(model);
        }

        return RedirectToAction(nameof(Recibido));
    }

    [HttpGet]
    public IActionResult Recibido() => View();

    /// <summary>
    /// Maximo de envios por hora por IP y por mail. El contador vive en memoria:
    /// se pierde si la app se reinicia y no es atomico, lo que alcanza para frenar
    /// abuso a esta escala.
    /// </summary>
    private bool ReservarEnvio(string ip, string mail)
    {
        var contadores = new[] { $"ext:ip:{ip}", $"ext:mail:{mail.Trim().ToLowerInvariant()}" }
            .Select(clave => _cache.GetOrCreate(clave, entrada =>
            {
                entrada.AbsoluteExpirationRelativeToNow = TimeSpan.FromHours(1);
                return new int[1];
            })!)
            .ToList();

        if (contadores.Any(c => c[0] >= MaxEnviosPorHora)) return false;

        foreach (var contador in contadores) Interlocked.Increment(ref contador[0]);
        return true;
    }

    /// <summary>
    /// Cloudflare Turnstile: el widget del formulario deja un token y aca se le
    /// pregunta a Cloudflare si es valido. Frena los envios automatizados que
    /// el honeypot y el limite por IP/mail no alcanzan (bots que rotan IP y mail).
    /// </summary>
    private async Task<bool> PasaCaptchaAsync()
    {
        try
        {
            var respuesta = await _http.CreateClient().PostAsync(
                "https://challenges.cloudflare.com/turnstile/v0/siteverify",
                new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["secret"] = _config["Turnstile:SecretKey"] ?? "",
                    ["response"] = Request.Form["cf-turnstile-response"].ToString(),
                    ["remoteip"] = HttpContext.Connection.RemoteIpAddress?.ToString() ?? ""
                }));
            using var json = System.Text.Json.JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
            return json.RootElement.GetProperty("success").GetBoolean();
        }
        catch (Exception ex)
        {
            // Si Cloudflare no responde, el pedido pasa igual: es un aviso sobre un
            // menor y no puede perderse. Siguen el honeypot y el limite por hora.
            _logger.LogWarning(ex, "No se pudo validar el captcha con Cloudflare");
            return true;
        }
    }

    private static int EdadA(DateTime nacimiento)
    {
        var hoy = DateTime.Today;
        var edad = hoy.Year - nacimiento.Year;
        if (nacimiento.Date > hoy.AddYears(-edad)) edad--;
        return edad;
    }

    private async Task CargarListas(CasoExternoViewModel model)
    {
        model.Entidades = (await _catalogo.GetEntidadesAsync())
            .Select(e => new EntidadViewModel { Id = e.Id, Nombre = e.Nombre })
            .ToList();

        model.Grupos = (await _catalogo.GetGruposConCriteriosAsync())
            .Select(g => new GrupoViewModel
            {
                Id = g.Id,
                Nombre = g.Nombre,
                Criterios = g.Criterios.Select(c => new CriterioViewModel { Id = c.Id, Descripcion = c.Nombre }).ToList()
            })
            .ToList();
    }
}
