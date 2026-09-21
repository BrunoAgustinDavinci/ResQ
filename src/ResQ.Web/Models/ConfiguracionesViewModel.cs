using System.ComponentModel.DataAnnotations;

namespace ResQ.Web.Models;

public class EntidadListViewModel
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? Direccion { get; set; }
    public string? Telefono { get; set; }
    public string? Mail { get; set; }
}

public class EntidadFormViewModel
{
    public int Id { get; set; }

    [Required(ErrorMessage = "El nombre es obligatorio")]
    [Display(Name = "Nombre")]
    public string Nombre { get; set; } = string.Empty;

    [Display(Name = "Dirección")]
    public string? Direccion { get; set; }

    [Display(Name = "Teléfono")]
    public string? Telefono { get; set; }

    [EmailAddress(ErrorMessage = "Email inválido")]
    [Display(Name = "Email")]
    public string? Mail { get; set; }

    [Url(ErrorMessage = "Tiene que ser una dirección web completa (https://...)")]
    [StringLength(255)]
    [Display(Name = "Sitio web")]
    public string? SitioWeb { get; set; }
}
