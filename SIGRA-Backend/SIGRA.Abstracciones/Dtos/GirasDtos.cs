namespace SIGRA.Abstracciones.Dtos;

public sealed class BoletaFuenteResumenGiraDto
{
    public int IdTicket { get; init; }
    public long? NumeroBoleta { get; init; }
    public string TipoServicio { get; init; } = "";
    public string? Resolucion { get; init; }
    public string? Equipos { get; init; }
    public string? Facturas { get; init; }
    public string? Garantias { get; init; }
}

public sealed class ResumenEjecutivoGiraDto
{
    public string Estado { get; init; } = "";
    public string? Texto { get; init; }
    public string? Detalle { get; init; }
    public int CantidadBoletas { get; init; }
    public DateTime? FechaGeneracion { get; init; }
}

public class CrearGiraDto
{
    public string Nombre { get; set; } = "";
    public string Tipo { get; set; } = "";
    public DateTime? FechaInicio { get; set; }
    public string Objetivo { get; set; } = "";
    public int? IdVehiculo { get; set; }
    public List<int> Tecnicos { get; set; } = new();
    public bool ConfirmarTecnicosOcupados { get; set; }
    public SitioInstalacionGiraDto? SitioInstalacion { get; set; }
}

public sealed class SitioInstalacionGiraDto
{
    public string? Nombre { get; set; }
    public decimal? Latitud { get; set; }
    public decimal? Longitud { get; set; }
    public bool? PropiedadRadifax { get; set; }
    public string? ResultadoCobertura { get; set; }
    public string? ReferenciaAnalisis { get; set; }
    public string? ReferenciaPermiso { get; set; }
}

public sealed class InstalacionPreviaGiraDto
{
    public int? IdGira { get; init; }
    public string? CodigoGira { get; init; }
    public int? IdEquipo { get; init; }
    public string? NumeroSerie { get; init; }
    public string? NombreGira { get; init; }
    public string NombreSitio { get; init; } = "";
    public DateTime FechaAntecedente { get; init; }
    public bool? PropiedadRadifax { get; init; }
}

public class OpcionGiraDto
{
    public int Id { get; set; }
    public string Nombre { get; set; } = "";
}

public class CrearVehiculoGiraDto
{
    public string Placa { get; set; } = "";
    public string? Descripcion { get; set; }
}

public class GiraListadoDto
{
    public int IdGira { get; set; }
    public string Codigo { get; set; } = "";
    public string Nombre { get; set; } = "";
    public string Tipo { get; set; } = "";
    public DateTime FechaInicio { get; set; }
    public string Estado { get; set; } = "";
    public string Tecnicos { get; set; } = "";
    public string TecnicosIds { get; set; } = "";
    public int? MinutosEstimadosCierre { get; set; }
    public int? MinutosReales { get; set; }
    public int BoletasPendientes { get; set; }
    public int BoletasTotales { get; set; }
    public int BoletasCerradas { get; set; }
    public bool ExpressFormalizada { get; set; }
    public DateTime? FechaRegresoReal { get; set; }
    public DateTime? FechaSalidaReal { get; set; }
    public bool SalidaIngresadaManual { get; set; }
    public bool RegresoIngresadoManual { get; set; }
    public string? ObservacionesCierre { get; set; }
    public string? IncidentesCierre { get; set; }
    public string? AtencionAdicional { get; set; }
    public string? ExcepcionRegreso { get; set; }
    public string? MotivoBoletasAbiertas { get; set; }
    /// <summary>Planificada y su fecha ya pasó sin que la gira iniciara.</summary>
    public bool Atrasada { get; set; }
    public string? NombreSitioInstalacion { get; set; }
    public decimal? LatitudSitioInstalacion { get; set; }
    public decimal? LongitudSitioInstalacion { get; set; }
    public bool? PropiedadRadifaxSitio { get; set; }
    public string? ReferenciaAnalisisSitio { get; set; }
    public int? IdGiraPreviaSitio { get; set; }
    public string? CodigoGiraPreviaSitio { get; set; }
    public int? IdEquipoPrevioSitio { get; set; }
}

public class CancelarGiraDto
{
    public string Motivo { get; set; } = "";
}

public class AgregarClienteGiraDto
{
    public int IdCliente { get; set; }
    public int IdTecnico { get; set; }
    public int MinutosEstimados { get; set; }
}

public class CrearGiraExpressDto
{
    public int IdCliente { get; set; }
    public int IdTecnico { get; set; }
    public string Motivo { get; set; } = "";
}

public class FormalizarGiraExpressDto
{
    public string Nombre { get; set; } = "";
    public string Objetivo { get; set; } = "";
    public int? IdVehiculo { get; set; }
    public List<int> Tecnicos { get; set; } = new();
    public bool ConfirmarTecnicosOcupados { get; set; }
}

public class OrdenParadasGiraDto
{
    public List<int> Paradas { get; set; } = new();
}

public class ActualizarEquiposGiraDto
{
    public int IdTecnico { get; set; }
    public int? IdEquipoManual { get; set; }
}

public class ParadaGiraDto
{
    public int IdGiraCliente { get; set; }
    public int IdCliente { get; set; }
    public string Cliente { get; set; } = "";
    public string? Direccion { get; set; }
    public decimal? Latitud { get; set; }
    public decimal? Longitud { get; set; }
    public int? OrdenVisita { get; set; }
    public int? MinutosEstimados { get; set; }
    public DateTime? FechaLlegada { get; set; }
    public int? IdTecnicoResponsable { get; set; }
    public int? IdTicketExpress { get; set; }
    public long? NumeroBoletaExpress { get; set; }
    public string? EstadoBoletaExpress { get; set; }
    public int? TecnicoBoletaExpress { get; set; }
    public List<EquipoGiraDto> Equipos { get; set; } = new();
}

public class EquipoGiraDto
{
    public int IdGiraCliente { get; set; }
    public int IdEquipo { get; set; }
    public string NumeroSerie { get; set; } = "";
    public string Modelo { get; set; } = "";
    public int? IdTicket { get; set; }
    public int? IdTicketExistente { get; set; }
    public string? Estado { get; set; }
    public long? NumeroBoleta { get; set; }
    public int? IdTecnicoAsignado { get; set; }
}

public class ChecklistGiraDto
{
    public string Item { get; set; } = "";
    public bool Obligatorio { get; set; }
    public bool Confirmado { get; set; }
    public int? IdEquipo { get; set; }
    public int? IdUsuarioConfirma { get; set; }
    public DateTime? FechaConfirmacion { get; set; }
}

public class CoordenadasGiraDto
{
    public decimal? Latitud { get; set; }
    public decimal? Longitud { get; set; }
}

public class ConfiguracionGirasDto
{
    public int MinutosJornada { get; set; }
}

public class OperacionTecnicoGiraDto
{
    public string Operacion { get; set; } = "";
    public string? Item { get; set; }
    public int? IdGiraCliente { get; set; }
    public int? IdEquipo { get; set; }
    public bool ConfirmarConflicto { get; set; }
}

public class CerrarGiraDto
{
    public bool ConfirmarBoletasPendientes { get; set; }
    public string? MotivoBoletasAbiertas { get; set; }
    public bool ConfirmarRegresosPendientes { get; set; }
    public string? ExcepcionRegreso { get; set; }
    public string? Observaciones { get; set; }
    public string? Incidentes { get; set; }
    public string? AtencionAdicional { get; set; }
    public DateTime? SalidaManual { get; set; }
    public DateTime? RegresoManual { get; set; }
    public List<VentaGiraEntradaDto> Ventas { get; set; } = new();
    public bool ConfirmarSinStock { get; set; }
}

public class VentaGiraEntradaDto
{
    public int IdCliente { get; set; }
    public int IdEquipo { get; set; }
    public int Cantidad { get; set; }
    public decimal Monto { get; set; }
}

public class BoletaPendienteGiraDto
{
    public int IdGira { get; set; }
    public string? CodigoGira { get; set; }
    public int IdTicket { get; set; }
    public long? NumeroBoleta { get; set; }
    public string Cliente { get; set; } = string.Empty;
    public string Estado { get; set; } = string.Empty;
    public DateTime FechaRecepcion { get; set; }
}

public class VentaGiraDto
{
    public int IdGiraVenta { get; set; }
    public int IdGira { get; set; }
    public string? CodigoGira { get; set; }
    public string Cliente { get; set; } = "";
    public string Equipo { get; set; } = "";
    public int Cantidad { get; set; }
    public decimal Monto { get; set; }
    public string Estado { get; set; } = "";
    public DateTime Fecha { get; set; }
}

public class FiltroAuditoriaGirasDto
{
    public int? IdGira { get; set; }
    public int? IdUsuario { get; set; }
    public DateTime? Desde { get; set; }
    public DateTime? Hasta { get; set; }
}

public class AuditoriaGiraDto
{
    public long IdAuditoria { get; set; }
    public int? IdGira { get; set; }
    public string? CodigoGira { get; set; }
    public int? IdUsuario { get; set; }
    public string Usuario { get; set; } = "";
    public string Accion { get; set; } = "";
    public DateTime Fecha { get; set; }
    public string? Detalle { get; set; }
    public string AccionTexto { get; set; } = "";
    public List<LineaAuditoriaDto> Lineas { get; set; } = new();
}

public class LineaAuditoriaDto
{
    public string Etiqueta { get; set; } = "";
    public string Valor { get; set; } = "";
    public string? Antes { get; set; }
}

// Datos para los avisos de la campana y para tomar la hora de regreso que registraron los técnicos.
public class AvisoGiraDto
{
    public int IdGira { get; set; }
    public string Codigo { get; set; } = "";
    public string Nombre { get; set; } = "";
    public DateTime FechaInicio { get; set; }
    public int? IdCoordinador { get; set; }
    public int SinRegreso { get; set; }
    public DateTime? UltimoRegreso { get; set; }
}
