using System.ComponentModel.DataAnnotations;

namespace ResQ.Web.Models;

/// <summary>
/// FORM-EXT: formulario publico. Mismos campos y reglas que el alta interna
/// (ReglasFormulario) salvo la prioridad, que la define quien revisa.
/// </summary>
public class CasoExternoViewModel
{
    [Required(ErrorMessage = "El nombre del solicitante es obligatorio")]
    [StringLength(100, ErrorMessage = "Máximo 100 caracteres")]
    [Display(Name = "Nombre y apellido del solicitante")]
    public string NombreSolicitante { get; set; } = string.Empty;

    [Required(ErrorMessage = "El email del solicitante es obligatorio")]
    [EmailAddress(ErrorMessage = "Email inválido")]
    [StringLength(100, ErrorMessage = "Máximo 100 caracteres")]
    [Display(Name = "Email del solicitante")]
    public string MailSolicitante { get; set; } = string.Empty;

    [Required(ErrorMessage = "El teléfono del solicitante es obligatorio")]
    [RegularExpression(ReglasFormulario.Telefono, ErrorMessage = ReglasFormulario.TelefonoMensaje)]
    [Display(Name = "Teléfono del solicitante")]
    public string TelefonoSolicitante { get; set; } = string.Empty;

    [Required(ErrorMessage = "El nombre del menor es obligatorio")]
    [StringLength(100, ErrorMessage = "Máximo 100 caracteres")]
    [Display(Name = "Apellido y nombre del niño/a o adolescente")]
    public string NombreMenor { get; set; } = string.Empty;

    [Required(ErrorMessage = "El DNI es obligatorio")]
    [RegularExpression(ReglasFormulario.Dni, ErrorMessage = ReglasFormulario.DniMensaje)]
    [Display(Name = "DNI")]
    public string? DNI { get; set; }

    [Required(ErrorMessage = "La fecha de nacimiento es obligatoria")]
    [FechaNacimientoMenor]
    [Display(Name = "Fecha de nacimiento")]
    public DateTime? FechaNacimiento { get; set; }

    [StringLength(100, ErrorMessage = "Máximo 100 caracteres")]
    [Display(Name = "Calle")]
    public string? Calle { get; set; }

    [Required(ErrorMessage = "El número es obligatorio")]
    [RegularExpression(ReglasFormulario.Altura, ErrorMessage = ReglasFormulario.AlturaMensaje)]
    [Display(Name = "Número")]
    public string Altura { get; set; } = string.Empty;

    [Required(ErrorMessage = "El código postal es obligatorio")]
    [RegularExpression(ReglasFormulario.CodigoPostal, ErrorMessage = ReglasFormulario.CodigoPostalMensaje)]
    [Display(Name = "Código postal")]
    public string CodigoPostal { get; set; } = string.Empty;

    [Range(1, int.MaxValue, ErrorMessage = "Seleccionar la institución que solicita")]
    [Display(Name = "Institución que solicita el ingreso")]
    public int EntidadId { get; set; }

    [StringLength(4000, ErrorMessage = "Máximo 4000 caracteres")]
    [Display(Name = "Comentarios (situación habitacional, grupo familiar, contexto social)")]
    public string? Comentarios { get; set; }

    [Display(Name = "¿Requiere mesa de articulación?")]
    public bool RequiereMesaArticulacion { get; set; }

    public List<int> CriteriosSeleccionados { get; set; } = new();

    /// <summary>Honeypot: oculto por CSS, un usuario real nunca lo completa.</summary>
    public string? Sitio { get; set; }

    public List<EntidadViewModel> Entidades { get; set; } = new();
    public List<GrupoViewModel> Grupos { get; set; } = new();
}
