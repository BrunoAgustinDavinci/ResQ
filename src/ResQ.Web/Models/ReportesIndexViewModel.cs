namespace ResQ.Web.Models;

public class ReportesIndexViewModel
{
    public int TotalCasos { get; set; }
    public int CasosCriticos { get; set; }
    public int CasosTerminados { get; set; }
    public int CasosEnProgreso { get; set; }

    public List<EstadisticaItemViewModel> PorEstado { get; set; } = new();
    public List<EstadisticaItemViewModel> PorPrioridad { get; set; } = new();
    public List<EstadisticaItemViewModel> PorResponsable { get; set; } = new();
    public List<EstadisticaMesViewModel> PorMes { get; set; } = new();
}

public class EstadisticaItemViewModel
{
    public string Nombre { get; set; } = string.Empty;
    public int Cantidad { get; set; }
    public double Porcentaje { get; set; }
    public string Color { get; set; } = "primary";
}

public class EstadisticaMesViewModel
{
    public string Mes { get; set; } = string.Empty;
    public int Cantidad { get; set; }
}
