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

    /// <summary>false = eliminado: se conserva la fila porque el historial y los logs la referencian.</summary>
    public bool Activo { get; set; } = true;

    /// <summary>Ruta relativa dentro de wwwroot; null si no cargo foto.</summary>
    public string? FotoPerfil { get; set; }

    /// <summary>Contraseñas erradas seguidas. Vuelve a cero al entrar bien.</summary>
    public int IntentosFallidos { get; set; }

    /// <summary>Hasta cuando esta bloqueada la cuenta; null si no lo esta.</summary>
    public DateTime? BloqueadoHasta { get; set; }

    // NOT-01: al menos una de las dos queda siempre activa.
    public bool NotificarPorMail { get; set; } = true;
    public bool NotificarEnApp { get; set; } = true;

    /// <summary>PWD-01: si lo creo un administrador, tiene que cambiar la
    /// contraseña en el primer login (la que puso el admin es solo para el alta).</summary>
    public bool DebeCambiarContrasena { get; set; }

    // Navegación
    public virtual Rol? Rol { get; set; }
    public virtual ICollection<Formulario> FormulariosResponsable { get; set; } = new List<Formulario>();
    public virtual ICollection<Historial> Historiales { get; set; } = new List<Historial>();
    public virtual ICollection<LogSistema> Logs { get; set; } = new List<LogSistema>();
    public virtual ICollection<TokenAutenticacion> Tokens { get; set; } = new List<TokenAutenticacion>();

    // Propiedades calculadas
    public string NombreCompleto => $"{Nombre} {Apellido}";
}
