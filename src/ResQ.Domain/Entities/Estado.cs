using ResQ.Domain.Common;

namespace ResQ.Domain.Entities;

public class Estado : BaseEntity
{
    public string Nombre { get; set; } = string.Empty;

    /// <summary>Posición de la columna en el tablero, de izquierda a derecha.</summary>
    public int Orden { get; set; }

    /// <summary>Color de acento de la columna y las tarjetas (ej. "#2C7A8C").</summary>
    public string ColorHex { get; set; } = "#8A8178";

    /// <summary>Variante de Bootstrap para badges y barras (ej. "primary", "danger").</summary>
    public string ColorBootstrap { get; set; } = "secondary";

    /// <summary>Estado con el que nace un caso nuevo. Debería haber exactamente uno.</summary>
    public bool EsInicial { get; set; }

    /// <summary>Estado que da el caso por cerrado.</summary>
    public bool EsFinal { get; set; }

    /// <summary>Estado "Archivado": solo lo ve y lo usa el supervisor; su columna del tablero se muestra a pedido.</summary>
    public bool EsArchivo { get; set; }

    // EST-AUTO: transicion automatica si un caso se queda sin actualizarse.
    // Los dos van juntos: o estan los dos, o ninguno.
    /// <summary>Dias sin actividad en este estado antes de pasar solo al destino. Null: no auto-transiciona.</summary>
    public int? DiasParaAutoTransicion { get; set; }
    public int? IdEstadoDestinoAutoTransicion { get; set; }

    // Navegación
    public virtual Estado? EstadoDestinoAutoTransicion { get; set; }
    public virtual ICollection<Formulario> Formularios { get; set; } = new List<Formulario>();
}
