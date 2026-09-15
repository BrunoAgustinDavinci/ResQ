namespace ResQ.Application.DTOs;

/// <summary>
/// Datos de referencia que necesita la plantilla para ofrecer valores validos
/// y que necesita la lectura para traducir esos nombres de vuelta a ids.
/// </summary>
public class DatosMaestrosDto
{
    public List<OpcionDto> Entidades { get; set; } = new();
    public List<OpcionDto> Prioridades { get; set; } = new();
    public List<CriterioConGrupoDto> Criterios { get; set; } = new();

    /// <summary>
    /// El area solicitante no es una tabla: el formulario guarda un valor de
    /// texto ("escuela") y muestra una etiqueta ("Escuela (Primaria)"). En la
    /// plantilla se escribe la etiqueta y hay que traducirla al valor.
    /// </summary>
    public List<OpcionTextoDto> AreasSolicitante { get; set; } = new();
}

public class OpcionTextoDto
{
    public string Valor { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
}

public class CriterioConGrupoDto
{
    public int Id { get; set; }
    public string Grupo { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
}

/// <summary>
/// Un formulario leido del Excel. Los campos van como texto salvo donde el
/// tipo importa, porque el objetivo es volcarlos en el formulario de pantalla
/// para que una persona los revise antes de guardar: la validacion de negocio
/// la hace el formulario, no el importador.
/// </summary>
public class FormularioImportadoDto
{
    public string? NombreMenor { get; set; }
    public string? DNI { get; set; }
    public string? FechaNacimiento { get; set; }   // yyyy-MM-dd, listo para un input date
    public int? Edad { get; set; }
    public string? Calle { get; set; }
    public string? Altura { get; set; }
    public string? CodigoPostal { get; set; }
    public string? InstitucionEducativa { get; set; }

    public string? NombreSolicitante { get; set; }
    public string? MailSolicitante { get; set; }
    public string? TelefonoSolicitante { get; set; }

    public string? Comentarios { get; set; }
    public bool RequiereMesaArticulacion { get; set; }
    public string? MesaArticulacion { get; set; }
    public string? AreaSolicitante { get; set; }

    public int? EntidadId { get; set; }
    public int? PrioridadId { get; set; }
    public List<int> CriteriosSeleccionados { get; set; } = new();
}

public class ImportacionResultadoDto
{
    public bool Exito { get; set; }

    /// <summary>Problemas que impiden usar el archivo (formato roto, hoja faltante).</summary>
    public List<string> Errores { get; set; } = new();

    /// <summary>
    /// Cosas que se pudieron resolver pero conviene que la persona revise
    /// (por ejemplo una entidad escrita distinta a las de la lista).
    /// </summary>
    public List<string> Advertencias { get; set; } = new();

    public FormularioImportadoDto Datos { get; set; } = new();
}
