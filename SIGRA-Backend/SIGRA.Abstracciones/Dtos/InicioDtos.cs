namespace SIGRA.Abstracciones.Dtos;

public class IndicadoresSistemaDto
{
    public int BoletasAbiertas { get; set; }
    public int BoletasSinTecnico { get; set; }
    public long? PrimeraBoleta { get; set; }
    public string? PrimerTecnico { get; set; }
    public int ContratosVigentes { get; set; }
    public int ContratosPorVencer { get; set; }
    public int ContratosProgramados { get; set; }
    public int GirasPendientes { get; set; }
    public int GirasEnCurso { get; set; }
    public decimal FacturadoMes { get; set; }
    public decimal FacturadoMesUsd { get; set; }
    public int FacturasMes { get; set; }
    public int PagosPendientes { get; set; }
    public int EquiposEnGarantia { get; set; }
    public int FrecuenciasVigentes { get; set; }
    public int FrecuenciasPorRenovar { get; set; }
    public int FrecuenciasVencidas { get; set; }
    public int ClientesActivos { get; set; }
    public int ClientesConContrato { get; set; }
    public int ClientesNuevosTrimestre { get; set; }
}

// Cada bloque va en null cuando el rol no puede consultar ese módulo.
public class InicioDto
{
    public DateTime Actualizado { get; set; }
    public BoletasInicioDto? Boletas { get; set; }
    public ContratosInicioDto? Contratos { get; set; }
    public GirasInicioDto? Giras { get; set; }
    public FacturacionInicioDto? Facturacion { get; set; }
    public FrecuenciasInicioDto? Frecuencias { get; set; }
    public ClientesInicioDto? Clientes { get; set; }
    public List<AlertaDto> Pendientes { get; set; } = new();
    public int TotalPendientes { get; set; }
}

public class GirasInicioDto { public int Pendientes { get; set; } public int EnCurso { get; set; } }
public class BoletasInicioDto { public int Abiertas { get; set; } public int SinTecnico { get; set; } public long? PrimeraBoleta { get; set; } public string? PrimerTecnico { get; set; } }
public class ContratosInicioDto { public int Vigentes { get; set; } public int PorVencer { get; set; } public int Programados { get; set; } public int ClientesConContrato { get; set; } }
public class FacturacionInicioDto { public decimal TotalMes { get; set; } public decimal TotalMesUsd { get; set; } public int FacturasMes { get; set; } public int PagosPendientes { get; set; } public int EquiposEnGarantia { get; set; } }
public class FrecuenciasInicioDto { public int Vigentes { get; set; } public int PorRenovar { get; set; } public int Vencidas { get; set; } }
public class ClientesInicioDto { public int Activos { get; set; } public int ConContrato { get; set; } public int NuevosTrimestre { get; set; } }
