using ResQ.Domain.Common;

namespace ResQ.Domain.Entities;

/// <summary>
/// Turno vinculado a un caso (medico, psicologico, asistencia social).
/// Por ahora es un recordatorio interno del equipo: no se coordina con la
/// familia ni con la institucion desde el sistema.
/// </summary>
public class Turno : BaseEntity
{
    public int IdFormulario { get; set; }

    /// <summary>Quien lo cargo.</summary>
    public int IdUsuario { get; set; }

    public string Tipo { get; set; } = string.Empty;
    public DateTime FechaHora { get; set; }
    public string? Lugar { get; set; }
    public string? Nota { get; set; }
    public string Estado { get; set; } = "Pendiente";

    /// <summary>Cuando se mando el recordatorio, para no repetirlo.</summary>
    public DateTime? RecordatorioEnviado { get; set; }

    // Navegación
    public virtual Formulario? Formulario { get; set; }
    public virtual Usuario? Usuario { get; set; }
}
