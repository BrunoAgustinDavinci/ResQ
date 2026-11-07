namespace ResQ.Application.DTOs;

public class UsuarioDto
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Apellido { get; set; } = string.Empty;
    public string Mail { get; set; } = string.Empty;
    public DateTime FechaDeIngreso { get; set; }
    public int IdRol { get; set; }
    public string NombreRol { get; set; } = string.Empty;
    public bool EmailVerificado { get; set; }
    public string? FotoPerfil { get; set; }
    public int CasosAsignados { get; set; }
    public bool DebeCambiarContrasena { get; set; }
    public string NombreCompleto => $"{Nombre} {Apellido}";
}
