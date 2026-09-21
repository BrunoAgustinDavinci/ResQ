namespace ResQ.Application.DTOs;

public class NotificacionDto
{
    public int Id { get; set; }
    public string Tipo { get; set; } = string.Empty;
    public string Texto { get; set; } = string.Empty;
    public string? Link { get; set; }
    public DateTime Fecha { get; set; }
    public bool Leida { get; set; }
}

/// <summary>Preferencias de aviso de un usuario. Al menos una tiene que quedar activa.</summary>
public class PreferenciasNotificacionDto
{
    public bool PorMail { get; set; } = true;
    public bool EnApp { get; set; } = true;
}
