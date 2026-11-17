namespace ResQ.Application.DTOs;

/// <summary>Id 0 = alta; Id > 0 = edicion. Vale para todos los maestros de abajo.</summary>
public class EstadoMaestroDto
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public int Orden { get; set; }
    public string ColorHex { get; set; } = "#8A8178";
    public string ColorBootstrap { get; set; } = "secondary";
    public bool EsInicial { get; set; }
    public bool EsFinal { get; set; }
    public bool EsArchivo { get; set; }

    // EST-AUTO: van juntos, o los dos o ninguno.
    public int? DiasParaAutoTransicion { get; set; }
    public int? IdEstadoDestinoAutoTransicion { get; set; }

    /// <summary>Casos que hoy están en este estado. Solo lectura.</summary>
    public int CasosAsociados { get; set; }
}

public class PrioridadMaestroDto
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public int Orden { get; set; }
    public string ColorBootstrap { get; set; } = "secondary";
    public bool EsCritica { get; set; }
    public int CasosAsociados { get; set; }
}

public class GrupoMaestroDto
{
    public int Id { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public int CriteriosAsociados { get; set; }
}

public class CriterioMaestroDto
{
    public int Id { get; set; }
    public int IdGrupo { get; set; }
    public string NombreGrupo { get; set; } = string.Empty;
    public string Descripcion { get; set; } = string.Empty;
    public int CasosAsociados { get; set; }
}

