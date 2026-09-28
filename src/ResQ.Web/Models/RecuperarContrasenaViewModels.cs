using System.ComponentModel.DataAnnotations;

namespace ResQ.Web.Models;

public class OlvideContrasenaViewModel
{
    [Required(ErrorMessage = "El email es obligatorio")]
    [EmailAddress(ErrorMessage = "Email inválido")]
    [Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;
}

public class RestablecerContrasenaViewModel
{
    [Required(ErrorMessage = "El email es obligatorio")]
    [EmailAddress(ErrorMessage = "Email inválido")]
    [Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "El código es obligatorio")]
    [RegularExpression(@"^\d{6}$", ErrorMessage = "El código tiene 6 dígitos")]
    [Display(Name = "Código")]
    public string Codigo { get; set; } = string.Empty;

    [Required(ErrorMessage = "La contraseña es obligatoria")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "La contraseña tiene que tener al menos 8 caracteres")]
    [DataType(DataType.Password)]
    [Display(Name = "Nueva contraseña")]
    public string Contrasena { get; set; } = string.Empty;

    [Compare(nameof(Contrasena), ErrorMessage = "Las contraseñas no coinciden")]
    [DataType(DataType.Password)]
    [Display(Name = "Repetir contraseña")]
    public string Repetir { get; set; } = string.Empty;
}

/// <summary>PWD-01: cambio obligatorio en el primer login de un usuario creado
/// por un administrador. No pide email ni código: ya se verificó con MFA.</summary>
public class CambiarContrasenaObligatoriaViewModel
{
    [Required(ErrorMessage = "La contraseña es obligatoria")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "La contraseña tiene que tener al menos 8 caracteres")]
    [DataType(DataType.Password)]
    [Display(Name = "Contraseña nueva")]
    public string Contrasena { get; set; } = string.Empty;

    [Compare(nameof(Contrasena), ErrorMessage = "Las contraseñas no coinciden")]
    [DataType(DataType.Password)]
    [Display(Name = "Repetir contraseña")]
    public string Repetir { get; set; } = string.Empty;
}
