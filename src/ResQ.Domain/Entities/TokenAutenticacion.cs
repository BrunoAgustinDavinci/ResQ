using ResQ.Domain.Common;

namespace ResQ.Domain.Entities;

public class TokenAutenticacion : BaseEntity
{
    public int IdUsuario { get; set; }
    public string Token { get; set; } = string.Empty;
    public string TipoToken { get; set; } = string.Empty;
    public DateTime FechaGeneracion { get; set; }
    public DateTime? FechaExpiracion { get; set; }
    public bool EsValido { get; set; }

    // Navegación
    public virtual Usuario? Usuario { get; set; }
}
