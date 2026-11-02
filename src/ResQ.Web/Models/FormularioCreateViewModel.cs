using Microsoft.AspNetCore.Mvc.Rendering;
using System.ComponentModel.DataAnnotations;

namespace ResQ.Web.Models;

public class FormularioCreateViewModel
{
    public int Id { get; set; } // 0 = nuevo, >0 = edición

    // Información del Menor
    [Required(ErrorMessage = "El nombre del menor es obligatorio")]
    [StringLength(100, ErrorMessage = "Máximo 100 caracteres")]
    [Display(Name = "Nombre del menor")]
    public string NombreMenor { get; set; } = string.Empty;

    [Required(ErrorMessage = "El DNI es obligatorio")]
    [RegularExpression(ReglasFormulario.Dni, ErrorMessage = ReglasFormulario.DniMensaje)]
    [Display(Name = "DNI")]
    public string? DNI { get; set; }

    [Required(ErrorMessage = "La fecha de nacimiento es obligatoria")]
    [FechaNacimientoMenor]
    [Display(Name = "Fecha de nacimiento")]
    public DateTime? FechaNacimiento { get; set; }

    [Display(Name = "Edad")]
    [Range(0, 18, ErrorMessage = "La edad debe estar entre 0 y 18 años")]
    public int? Edad { get; set; }

    [StringLength(100, ErrorMessage = "Máximo 100 caracteres")]
    [Display(Name = "Calle")]
    public string? Calle { get; set; }

    [Required(ErrorMessage = "El número es obligatorio")]
    [RegularExpression(ReglasFormulario.Altura, ErrorMessage = ReglasFormulario.AlturaMensaje)]
    [Display(Name = "Número")]
    public string Altura { get; set; } = string.Empty;

    [Required(ErrorMessage = "El código postal es obligatorio")]
    [RegularExpression(ReglasFormulario.CodigoPostal, ErrorMessage = ReglasFormulario.CodigoPostalMensaje)]
    [Display(Name = "CP")]
    public string CodigoPostal { get; set; } = string.Empty;

    // DIR-01: lo que elige el buscador de direcciones (todo opcional).
    // Van como texto con punto decimal: un double? se leeria segun la cultura del
    // servidor (con coma en es-AR) y "-34.55" se interpretaria como -3455.
    public string? Latitud { get; set; }
    public string? Longitud { get; set; }
    public string? Localidad { get; set; }
    public string? IdDepartamentoGeoref { get; set; }

    [Display(Name = "Institución educativa")]
    public string? InstitucionEducativa { get; set; }

    // Información del Solicitante
    [Required(ErrorMessage = "El nombre del solicitante es obligatorio")]
    [StringLength(100, ErrorMessage = "Máximo 100 caracteres")]
    [Display(Name = "Nombre del solicitante")]
    public string NombreSolicitante { get; set; } = string.Empty;

    [Required(ErrorMessage = "El email es obligatorio")]
    [EmailAddress(ErrorMessage = "Email inválido")]
    [StringLength(100, ErrorMessage = "Máximo 100 caracteres")]
    [Display(Name = "Email del solicitante")]
    public string MailSolicitante { get; set; } = string.Empty;

    [Required(ErrorMessage = "El teléfono es obligatorio")]
    [RegularExpression(ReglasFormulario.Telefono, ErrorMessage = ReglasFormulario.TelefonoMensaje)]
    [Display(Name = "Teléfono del solicitante")]
    public string TelefonoSolicitante { get; set; } = string.Empty;

    // Información Adicional
    [StringLength(4000, ErrorMessage = "Máximo 4000 caracteres")]
    [Display(Name = "Comentarios")]
    public string? Comentarios { get; set; }

    [Display(Name = "¿Requiere mesa de articulación?")]
    public bool RequiereMesaArticulacion { get; set; }

    [StringLength(100, ErrorMessage = "Máximo 100 caracteres")]
    [Display(Name = "Mesa de articulación")]
    public string? MesaArticulacion { get; set; }

    // IDs de relaciones
    [Range(1, int.MaxValue, ErrorMessage = "Debe seleccionar una entidad")]
    [Display(Name = "Entidad")]
    public int EntidadId { get; set; }

    [Range(1, int.MaxValue, ErrorMessage = "Debe seleccionar una prioridad")]
    [Display(Name = "Prioridad")]
    public int PrioridadId { get; set; }

    // Criterios seleccionados
    public List<int> CriteriosSeleccionados { get; set; } = new();

    // Datos para los dropdowns
    public List<EntidadViewModel> Entidades { get; set; } = new();
    public List<PrioridadViewModel> Prioridades { get; set; } = new();
    public List<GrupoViewModel> Grupos { get; set; } = new();
}

// ViewModels auxiliares
public class EntidadViewModel
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
}

public class GrupoViewModel
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public List<CriterioViewModel> Criterios { get; set; } = new();
}

public class CriterioViewModel
{
    public int Id { get; set; }
    public string Descripcion { get; set; } = string.Empty;
}