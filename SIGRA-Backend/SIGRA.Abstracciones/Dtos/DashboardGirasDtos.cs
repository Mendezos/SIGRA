namespace SIGRA.Abstracciones.Dtos;

public class GiraDashboardDto
{
    public int IdGira { get; set; }
    public string Codigo { get; set; } = "";
    public string Nombre { get; set; } = "";
    public string Tipo { get; set; } = "";
    public string Estado { get; set; } = "";
    public DateTime FechaInicio { get; set; }
    public string Tecnicos { get; set; } = "";
    public int Clientes { get; set; }
    public int BoletasTotales { get; set; }
    public int BoletasCerradas { get; set; }
    public int? MinutosEstimadosCierre { get; set; }
    public int? MinutosReales { get; set; }
}

public class ProductividadGiraDto
{
    public int IdTecnico { get; set; }
    public string Tecnico { get; set; } = "";
    public int Giras { get; set; }
    public int ClientesVisitados { get; set; }
    public int BoletasCerradas { get; set; }
    public int? MinutosPromedio { get; set; }
}

public class CoberturaClienteDto
{
    public int IdCliente { get; set; }
    public string Cliente { get; set; } = "";
    public DateTime? UltimaVisita { get; set; }
    public int? DiasSinVisita { get; set; }
    public int VisitasPeriodo { get; set; }
}

public class CumplimientoGiraDto
{
    public DateTime Mes { get; set; }
    public int Planificadas { get; set; }
    public int Ejecutadas { get; set; }
}

public class DashboardGirasDto
{
    public List<GiraDashboardDto> Hoy { get; set; } = new();
    public List<GiraDashboardDto> Historial { get; set; } = new();
    public List<ProductividadGiraDto> Productividad { get; set; } = new();
    public List<CoberturaClienteDto> Cobertura { get; set; } = new();
    public List<CumplimientoGiraDto> Cumplimiento { get; set; } = new();
}
