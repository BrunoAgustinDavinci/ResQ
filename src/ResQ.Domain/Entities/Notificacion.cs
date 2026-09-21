using ResQ.Domain.Common;

namespace ResQ.Domain.Entities;

/// <summary>
/// Aviso para un usuario. La fila se crea siempre: es a la vez lo que muestra
/// la campanita y la cola de mails pendientes, asi que un SMTP caido no hace
/// fallar la accion que disparo el aviso (el envio lo reintenta el servicio en
/// segundo plano).
/// </summary>
public class Notificacion : BaseEntity
{
    /// <summary>A quien le llega.</summary>
    public int IdUsuario { get; set; }

    /// <summary>Quien la disparo; null si la genero el sistema (recordatorios).</summary>
    public int? IdActor { get; set; }

    public string Tipo { get; set; } = string.Empty;
    public string Texto { get; set; } = string.Empty;
    public string? Link { get; set; }
    public DateTime Fecha { get; set; }
    public bool Leida { get; set; }

    /// <summary>Segun las preferencias del destinatario al momento del aviso.</summary>
    public bool MostrarEnApp { get; set; } = true;
    public bool RequiereMail { get; set; }
    public DateTime? MailEnviado { get; set; }

    // Navegación
    public virtual Usuario? Usuario { get; set; }
}
