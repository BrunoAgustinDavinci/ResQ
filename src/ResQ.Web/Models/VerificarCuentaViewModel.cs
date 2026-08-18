using System.ComponentModel.DataAnnotations;

namespace ResQ.Web.Models;

public class VerificarCuentaViewModel
{
    [Required(ErrorMessage = "El email es obligatorio")]
    [EmailAddress(ErrorMessage = "Email inválido")]
    public string Email { get; set; } = string.Empty;

    [Required(ErrorMessage = "El código es obligatorio")]
    [StringLength(6, MinimumLength = 6, ErrorMessage = "El código tiene 6 dígitos")]
    public string Codigo { get; set; } = string.Empty;
}
