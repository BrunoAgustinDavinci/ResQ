using ResQ.Domain.Common;

namespace ResQ.Domain.Entities;

public class LogSistema : BaseEntity
{
    public int IdUsuario { get; set; }
    public string Accion { get; set; } = string.Empty;
    public string TablaAfectada { get; set; } = string.Empty;
    public DateTime Fecha { get; set; }
    public string? Detalle { get; set; }

    // Navegación
    public virtual Usuario? Usuario { get; set; }
}
