using System.ComponentModel.DataAnnotations;

namespace ResQ.Web.Models;

public class PerfilViewModel
{
    [Required(ErrorMessage = "El nombre es obligatorio")]
    [StringLength(50)]
    [Display(Name = "Nombre")]
    public string Nombre { get; set; } = string.Empty;

    [Required(ErrorMessage = "El apellido es obligatorio")]
    [StringLength(50)]
    [Display(Name = "Apellido")]
    public string Apellido { get; set; } = string.Empty;

    [Required(ErrorMessage = "El email es obligatorio")]
    [EmailAddress(ErrorMessage = "El email no tiene un formato válido")]
    [StringLength(100)]
    [Display(Name = "Email")]
    public string Mail { get; set; } = string.Empty;

    /// <summary>Solo lectura: si el rol actual puede cambiar el email.</summary>
    public bool PuedeEditarMail { get; set; }

    [Display(Name = "Avisos por mail")]
    public bool NotificarPorMail { get; set; } = true;

    [Display(Name = "Avisos en la aplicación")]
    public bool NotificarEnApp { get; set; } = true;

    [Display(Name = "Foto de perfil")]
    public IFormFile? Foto { get; set; }

    // Solo lectura: se muestran pero no se editan desde el perfil.
    public string? FotoPerfil { get; set; }
    public string NombreRol { get; set; } = string.Empty;
    public bool EmailVerificado { get; set; }
    public DateTime FechaDeIngreso { get; set; }

    public string Iniciales =>
        $"{(Nombre.Length > 0 ? Nombre[0] : '?')}{(Apellido.Length > 0 ? Apellido[0] : ' ')}".Trim().ToUpper();
}
