using ResQ.Domain.Common;

namespace ResQ.Domain.Entities;

public class Usuario : BaseEntity
{
    public string Nombre { get; set; } = string.Empty;
    public string Apellido { get; set; } = string.Empty;
    public string Mail { get; set; } = string.Empty;
    public string Contraseña { get; set; } = string.Empty;
    public DateTime FechaDeIngreso { get; set; }
    public int IdRol { get; set; }
    public bool EmailVerificado { get; set; }

    /// <summary>Ruta relativa dentro de wwwroot; null si no cargo foto.</summary>
    public string? FotoPerfil { get; set; }

    // Navegación
    public virtual Rol? Rol { get; set; }
    public virtual ICollection<Formulario> FormulariosResponsable { get; set; } = new List<Formulario>();
    public virtual ICollection<Historial> Historiales { get; set; } = new List<Historial>();
    public virtual ICollection<LogSistema> Logs { get; set; } = new List<LogSistema>();
    public virtual ICollection<TokenAutenticacion> Tokens { get; set; } = new List<TokenAutenticacion>();

    // Propiedades calculadas
    public string NombreCompleto => $"{Nombre} {Apellido}";
}
