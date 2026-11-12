using System.Net;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace ResQ.Application.Services;

public class SmtpSettings
{
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; } = 587;
    public bool UseSsl { get; set; } = true;
    public string UserName { get; set; } = string.Empty;
    public string Password { get; set; } = string.Empty;
    public string FromName { get; set; } = "ResQ Sistema";
    public string FromEmail { get; set; } = string.Empty;
}

public class EmailService
{
    private readonly SmtpSettings _settings;

    public EmailService(SmtpSettings settings)
    {
        _settings = settings;
    }

    internal static readonly byte[] Isotipo = LeerIsotipo();

    private static byte[] LeerIsotipo()
    {
        using var recurso = typeof(EmailService).Assembly.GetManifestResourceStream("ResQ.Application.Recursos.isotipo.png")!;
        using var memoria = new MemoryStream();
        recurso.CopyTo(memoria);
        return memoria.ToArray();
    }

    public async Task EnviarAsync(string destinatario, string asunto, string cuerpoHtml)
    {
        // MailKit y no System.Net.Mail: el SmtpClient de .NET ya no se entiende con
        // Gmail (corta la conexion antes de autenticar) y Microsoft lo da por obsoleto.
        var mensaje = new MimeMessage();
        mensaje.From.Add(new MailboxAddress(_settings.FromName, _settings.FromEmail));
        mensaje.To.Add(MailboxAddress.Parse(destinatario));
        mensaje.Subject = asunto;

        // El isotipo viaja dentro del mail (cid:isotipo): Gmail no muestra SVG ni imagenes de otro sitio sin permiso.
        var cuerpo = new BodyBuilder { HtmlBody = cuerpoHtml };
        cuerpo.LinkedResources.Add("isotipo.png", Isotipo, new ContentType("image", "png")).ContentId = "isotipo";
        mensaje.Body = cuerpo.ToMessageBody();

        using var client = new SmtpClient();
        await client.ConnectAsync(_settings.Host, _settings.Port,
            _settings.UseSsl ? SecureSocketOptions.StartTls : SecureSocketOptions.None);
        await client.AuthenticateAsync(_settings.UserName, _settings.Password);
        await client.SendAsync(mensaje);
        await client.DisconnectAsync(true);
    }

    // Banners de los mails: (fondo, color de la etiqueta, color del titulo, borde inferior).
    private static readonly (string Fondo, string Etiqueta, string Titulo, string? Borde) Oscuro = ("#17322F", "#E7A784", "#FFFFFF", null);
    private static readonly (string Fondo, string Etiqueta, string Titulo, string? Borde) Claro = ("#F6F3EE", "#A3401C", "#17322F", "#17322F");
    private static readonly (string Fondo, string Etiqueta, string Titulo, string? Borde) Verde = ("#1F5C55", "#F5C3A3", "#FFFFFF", null);
    private static readonly (string Fondo, string Etiqueta, string Titulo, string? Borde) Devuelto = ("#F6F3EE", "#A3401C", "#17322F", "#B4552E");

    private static string Plantilla((string Fondo, string Etiqueta, string Titulo, string? Borde) b, string etiqueta, string titulo, string contenido)
    {
        var borde = b.Borde is null ? "" : $"border-bottom:6px solid {b.Borde};";
        return $@"<!DOCTYPE html><html lang='es'><body style='margin:0;background:#E9E5DE;'>
<table role='presentation' width='100%' cellpadding='0' cellspacing='0' style='background:#E9E5DE;'><tr><td align='center' style='padding:32px 12px;'>
<table role='presentation' width='600' cellpadding='0' cellspacing='0' style='width:100%;max-width:600px;background:#FFFFFF;border-radius:16px;overflow:hidden;font-family:Figtree,Arial,Helvetica,sans-serif;color:#1D2A2A;'>
  <tr><td style='background:{b.Fondo};padding:32px 40px;{borde}'>
    <table role='presentation' width='100%' cellpadding='0' cellspacing='0'><tr>
      <td valign='top'>
        <div style='font-size:22px;font-weight:800;color:{b.Titulo};'>Res<span style='color:#B4552E;'>Q</span> <span style='font-size:13px;font-weight:600;opacity:.8;'>&nbsp;Municipio de San Miguel</span></div>
        <div style='margin-top:28px;font-size:12px;font-weight:700;letter-spacing:.1em;text-transform:uppercase;color:{b.Etiqueta};'>{etiqueta}</div>
        <div style='margin-top:8px;font-size:30px;font-weight:700;line-height:1.1;color:{b.Titulo};'>{titulo}</div>
      </td>
      <td width='110' align='right' valign='middle'><img src='cid:isotipo' width='96' height='96' alt='' style='display:block;'></td>
    </tr></table>
  </td></tr>
  <tr><td style='padding:36px 40px 32px;font-size:16px;line-height:1.55;'>{contenido}</td></tr>
  <tr><td style='border-top:1px solid #EFEAE2;background:#FAF8F4;padding:20px 40px;font-size:13px;line-height:1.5;color:#5B6563;'>
    <img src='cid:isotipo' width='28' height='28' alt='' style='vertical-align:middle;margin-right:10px;'>ResQ · Dirección de Articulación de San Miguel
  </td></tr>
</table></td></tr></table></body></html>";
    }

    private static string Codigo(string codigo) =>
        $"<div style='background:#F6F3EE;border-radius:14px;padding:26px;text-align:center;margin:22px 0;'><span style='font-size:44px;font-weight:800;letter-spacing:10px;color:#17322F;'>{codigo}</span></div>";

    private static string Aclaracion(string texto) =>
        $"<p style='margin:0;font-size:14px;line-height:1.55;color:#5B6563;'>{texto}</p>";

    public async Task EnviarCodigoVerificacionAsync(string destinatario, string nombre, string codigo)
    {
        var cuerpo = Plantilla(Oscuro, "Verificación de cuenta", "Te damos la bienvenida al equipo",
            $@"<p style='margin:0 0 14px;'>Usuario: <strong>{WebUtility.HtmlEncode(nombre)}</strong></p>
            <p style='margin:0;'>Cuenta creada en ResQ. Para activarla, ingresar el siguiente código de verificación:</p>
            {Codigo(codigo)}
            {Aclaracion("Este código expira en 24 horas. Si la cuenta no fue solicitada, ignorar este mail.")}");

        await EnviarAsync(destinatario, "Código de verificación — ResQ", cuerpo);
    }

    public async Task EnviarNotificacionAsync(string destinatario, string nombre, string texto)
    {
        var cuerpo = Plantilla(Claro, "Novedad en ResQ", "Hay movimiento en tus casos",
            $@"<p style='margin:0 0 14px;'>Usuario: <strong>{WebUtility.HtmlEncode(nombre)}</strong></p>
            <p style='margin:0 0 22px;font-size:17px;'>{texto}</p>
            {Aclaracion("Estos avisos por mail se pueden desactivar desde Mi perfil, en la aplicación.")}");

        await EnviarAsync(destinatario, "Novedad en ResQ", cuerpo);
    }

    public async Task EnviarCodigoRecuperacionAsync(string destinatario, string nombre, string codigo)
    {
        var cuerpo = Plantilla(Oscuro, "Restablecer contraseña", "Volvé a entrar a tu cuenta",
            $@"<p style='margin:0 0 14px;'>Usuario: <strong>{WebUtility.HtmlEncode(nombre)}</strong></p>
            <p style='margin:0;'>Se solicitó restablecer la contraseña. Ingresar este código en la pantalla de ResQ:</p>
            {Codigo(codigo)}
            {Aclaracion("Vence en 1 hora y se puede usar una sola vez. Si el cambio no fue solicitado, ignorar este mail: la contraseña sigue siendo la misma.")}");

        await EnviarAsync(destinatario, "Restablecer contraseña — ResQ", cuerpo);
    }

    public async Task EnviarCodigoMfaAsync(string destinatario, string nombre, string codigo)
    {
        var cuerpo = Plantilla(Oscuro, "Código de acceso", "Estás iniciando sesión",
            $@"<p style='margin:0 0 14px;'>Usuario: <strong>{WebUtility.HtmlEncode(nombre)}</strong></p>
            <p style='margin:0;'>Se está iniciando sesión con esta cuenta. El código de verificación es:</p>
            {Codigo(codigo)}
            {Aclaracion("Este código expira en 1 minuto. Si el inicio de sesión no fue propio, cambiar la contraseña de inmediato.")}");

        await EnviarAsync(destinatario, "Código de acceso MFA — ResQ", cuerpo);
    }

    /// <summary>Aviso a quien envió un caso: tomado o devuelto (mensajeHtml ya viene escapado).</summary>
    public async Task EnviarCasoAsync(string destinatario, string asunto, string mensajeHtml, bool devuelto)
    {
        var cuerpo = devuelto
            ? Plantilla(Devuelto, "Caso devuelto", "Necesitamos un poco más de información", $"<p style='margin:0;'>{mensajeHtml}</p>")
            : Plantilla(Verde, "Caso tomado", "Gracias por avisarnos. Ya lo acompañamos.", $"<p style='margin:0;'>{mensajeHtml}</p>");

        await EnviarAsync(destinatario, asunto, cuerpo);
    }
}
