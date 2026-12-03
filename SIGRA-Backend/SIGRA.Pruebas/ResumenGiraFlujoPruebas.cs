using NSubstitute;
using SIGRA.Abstracciones.Dtos;
using SIGRA.Abstracciones.Excepciones;
using SIGRA.Abstracciones.Interfaces.InterfacesDA;
using SIGRA.Abstracciones.Servicios;
using SIGRA.Flujo.Flujos;

namespace SIGRA.Pruebas;

public class ResumenGiraFlujoPruebas
{
    private readonly IGirasDA _da = Substitute.For<IGirasDA>();
    private readonly IModeloIA _modelo = Substitute.For<IModeloIA>();

    [Fact]
    public async Task GuardaTextoYDetalleDeTodasLasBoletasAunqueElModeloOmitaUnaGarantia()
    {
        _da.ObtenerBoletasResumenAsync(25, Arg.Any<CancellationToken>()).Returns(new List<BoletaFuenteResumenGiraDto>
        {
            new() { IdTicket = 12, NumeroBoleta = 102, TipoServicio = "Reparación", Resolucion = "Garantía", Garantias = "Proveedor · Caso P-44", Equipos = "Radio · Serie SN-1" },
            new() { IdTicket = 13, NumeroBoleta = 103, TipoServicio = "Instalación", Resolucion = "Reparado", Facturas = "F-201 (Emitida)" }
        });
        _modelo.Configurado.Returns(true);
        _modelo.ConsultarAsync(Arg.Any<SolicitudModeloIA>(), Arg.Any<CancellationToken>()).Returns(new RespuestaModeloIA
        {
            Bloques = [BloqueModeloIA.DeTexto("Se atendieron dos servicios.")]
        });

        await new ResumenGiraFlujo(_da, _modelo).GenerarAlCierreAsync(25, CancellationToken.None);

        await _modelo.Received(1).ConsultarAsync(Arg.Is<SolicitudModeloIA>(s =>
            s.Mensajes[0].Bloques[0].Texto!.Contains("P-44") && s.Mensajes[0].Bloques[0].Texto!.Contains("F-201")), Arg.Any<CancellationToken>());
        await _da.Received(1).GuardarResumenEjecutivoAsync(25, Arg.Is<ResumenEjecutivoGiraDto>(r =>
            r.Estado == "Generado" && r.CantidadBoletas == 2 && r.Texto == "Se atendieron dos servicios." &&
            r.Detalle!.Contains("Boleta 102") && r.Detalle.Contains("Boleta 103") &&
            r.Detalle.Contains("Caso P-44") && r.Detalle.Contains("F-201") && r.Detalle.Contains("SN-1")), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SinBoletasCerradasGuardaElEstadoSinConsultarClaude()
    {
        _da.ObtenerBoletasResumenAsync(25, Arg.Any<CancellationToken>()).Returns(new List<BoletaFuenteResumenGiraDto>());

        await new ResumenGiraFlujo(_da, _modelo).GenerarAlCierreAsync(25, CancellationToken.None);

        await _modelo.DidNotReceive().ConsultarAsync(Arg.Any<SolicitudModeloIA>(), Arg.Any<CancellationToken>());
        await _da.Received(1).GuardarResumenEjecutivoAsync(25,
            Arg.Is<ResumenEjecutivoGiraDto>(r => r.Estado == "SinDatos" && r.CantidadBoletas == 0), Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task SiClaudeNoRespondeConservaLosDatosDeCierre()
    {
        _da.ObtenerBoletasResumenAsync(25, Arg.Any<CancellationToken>()).Returns(new List<BoletaFuenteResumenGiraDto>
        {
            new() { IdTicket = 12, TipoServicio = "Reparación" }
        });
        _modelo.Configurado.Returns(true);
        _modelo.ConsultarAsync(Arg.Any<SolicitudModeloIA>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromException<RespuestaModeloIA>(new ModeloIANoDisponibleException("Tiempo agotado.")));

        await new ResumenGiraFlujo(_da, _modelo).GenerarAlCierreAsync(25, CancellationToken.None);

        await _da.Received(1).GuardarResumenEjecutivoAsync(25, Arg.Is<ResumenEjecutivoGiraDto>(r =>
            r.Estado == "NoDisponible" && r.Texto == null && r.Detalle!.Contains("Boleta ID 12")), Arg.Any<CancellationToken>());
    }
}
