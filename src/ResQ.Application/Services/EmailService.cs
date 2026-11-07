using System.Net;
using System.Net.Mail;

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

    public async Task EnviarAsync(string destinatario, string asunto, string cuerpoHtml)
    {
        using var client = new SmtpClient(_settings.Host, _settings.Port)
        {
            EnableSsl = _settings.UseSsl,
            Credentials = new NetworkCredential(_settings.UserName, _settings.Password)
        };

        var mensaje = new MailMessage
        {
            From = new MailAddress(_settings.FromEmail, _settings.FromName),
            Subject = asunto,
            Body = cuerpoHtml,
            IsBodyHtml = true
        };
        mensaje.To.Add(destinatario);

        await client.SendMailAsync(mensaje);
    }

    public async Task EnviarCodigoVerificacionAsync(string destinatario, string nombre, string codigo)
    {
        var cuerpo = $@"
        <div style='font-family:Inter,sans-serif;max-width:480px;margin:0 auto;padding:32px;'>
            <h2 style='color:#091426;'>Verificación de cuenta — ResQ</h2>
            <p>Usuario: <strong>{nombre}</strong></p>
            <p>Cuenta creada en ResQ. Para activarla, ingresar el siguiente código de verificación:</p>
            <div style='background:#f1f5f9;border-radius:12px;padding:24px;text-align:center;margin:24px 0;'>
                <span style='font-size:2.5rem;font-weight:800;letter-spacing:8px;color:#091426;'>{codigo}</span>
            </div>
            <p style='color:#64748b;font-size:0.875rem;'>Este código expira en 24 horas. Si la cuenta no fue solicitada, ignorar este mail.</p>
        </div>";

        await EnviarAsync(destinatario, "Código de verificación — ResQ", cuerpo);
    }

    public async Task EnviarNotificacionAsync(string destinatario, string nombre, string texto)
    {
        var cuerpo = $@"
        <div style='font-family:Inter,sans-serif;max-width:480px;margin:0 auto;padding:32px;'>
            <h2 style='color:#091426;'>ResQ</h2>
            <p>Usuario: <strong>{nombre}</strong></p>
            <p style='font-size:1.05rem;'>{texto}</p>
            <p style='color:#64748b;font-size:0.875rem;'>Estos avisos por mail se pueden desactivar desde
            Mi perfil, en la aplicación.</p>
        </div>";

        await EnviarAsync(destinatario, "Novedad en ResQ", cuerpo);
    }

    public async Task EnviarCodigoRecuperacionAsync(string destinatario, string nombre, string codigo)
    {
        var cuerpo = $@"
        <div style='font-family:Inter,sans-serif;max-width:480px;margin:0 auto;padding:32px;'>
            <h2 style='color:#091426;'>Restablecer contraseña — ResQ</h2>
            <p>Usuario: <strong>{nombre}</strong></p>
            <p>Se solicitó restablecer la contraseña. Ingresar este código en la pantalla de ResQ:</p>
            <div style='background:#f1f5f9;border-radius:12px;padding:24px;text-align:center;margin:24px 0;'>
                <span style='font-size:2.5rem;font-weight:800;letter-spacing:8px;color:#091426;'>{codigo}</span>
            </div>
            <p style='color:#64748b;font-size:0.875rem;'>Vence en 1 hora y se puede usar una sola vez.
            Si el cambio no fue solicitado, ignorar este mail: la contraseña sigue siendo la misma.</p>
        </div>";

        await EnviarAsync(destinatario, "Restablecer contraseña — ResQ", cuerpo);
    }

    public async Task EnviarCodigoMfaAsync(string destinatario, string nombre, string codigo)
    {
        var cuerpo = $@"
        <div style='font-family:Inter,sans-serif;max-width:480px;margin:0 auto;padding:32px;'>
            <h2 style='color:#091426;'>Código de acceso — ResQ</h2>
            <p>Usuario: <strong>{nombre}</strong></p>
            <p>Se está iniciando sesión con esta cuenta. El código de verificación es:</p>
            <div style='background:#f1f5f9;border-radius:12px;padding:24px;text-align:center;margin:24px 0;'>
                <span style='font-size:2.5rem;font-weight:800;letter-spacing:8px;color:#091426;'>{codigo}</span>
            </div>
            <p style='color:#64748b;font-size:0.875rem;'>Este código expira en 1 minuto. Si el inicio de sesión no fue propio, cambiar la contraseña de inmediato.</p>
        </div>";

        await EnviarAsync(destinatario, "Código de acceso MFA — ResQ", cuerpo);
    }
}
