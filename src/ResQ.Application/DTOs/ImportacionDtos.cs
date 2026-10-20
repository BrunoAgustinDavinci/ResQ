namespace ResQ.Application.DTOs;

/// <summary>
/// Datos de referencia que necesita la lectura para traducir los textos del
/// Excel (area solicitante, criterios) a ids de la base.
/// </summary>
public class DatosMaestrosDto
{
    public List<OpcionDto> Entidades { get; set; } = new();

    /// <summary>Entidad a la que van los casos cuya area solicitante no se reconoce.</summary>
    public int? EntidadGenericaId { get; set; }

    public List<CriterioConGrupoDto> Criterios { get; set; } = new();
}

public class CriterioConGrupoDto
{
    public int Id { get; set; }
    public string Grupo { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
}

/// <summary>
/// Un caso leido de una fila de la hoja de respuestas del Google Form. El
/// importador solo interpreta el archivo; las reglas de negocio las aplica
/// quien lo usa (ver ValidacionImportacion en la web).
/// </summary>
public class FilaImportadaDto
{
    /// <summary>Numero de fila en el Excel (para avisar "fila 4: ...").</summary>
    public int Fila { get; set; }

    /// <summary>Marca temporal del Google Form: cuando se completo el pedido.</summary>
    public DateTime? FechaCarga { get; set; }

    public string NombreMenor { get; set; } = string.Empty;
    public string DNI { get; set; } = string.Empty;
    public DateTime? FechaNacimiento { get; set; }
    public int? Edad { get; set; }
    public string? Calle { get; set; }
    public string? Altura { get; set; }

    public string NombreSolicitante { get; set; } = string.Empty;
    public string MailSolicitante { get; set; } = string.Empty;
    public string TelefonoSolicitante { get; set; } = string.Empty;

    public string? Comentarios { get; set; }
    public string? MesaArticulacion { get; set; }

    public int EntidadId { get; set; }
    public string? NombreEntidad { get; set; }
    public List<int> CriteriosSeleccionados { get; set; } = new();

    public bool DniDuplicado { get; set; }

    /// <summary>Impiden crear el caso.</summary>
    public List<string> Errores { get; set; } = new();

    /// <summary>Se puede crear, pero conviene revisarlo.</summary>
    public List<string> Advertencias { get; set; } = new();

    public bool Valida => Errores.Count == 0;
}

public class ImportacionResultadoDto
{
    /// <summary>Falso si el archivo no se pudo usar (no es un xlsx, faltan columnas).</summary>
    public bool Exito { get; set; }

    /// <summary>Problemas del archivo en general, no de una fila.</summary>
    public List<string> Errores { get; set; } = new();

    public List<FilaImportadaDto> Filas { get; set; } = new();
}
