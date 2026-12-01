using SIGRA.Abstracciones.Flujo;

namespace SIGRA.API.Servicios;

// Revisa cada hora si hay reportes del dashboard técnico por enviar (DAR-029).
public class ReportesProgramadosService(IServiceScopeFactory fabrica, ILogger<ReportesProgramadosService> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken detener)
    {
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(45), detener);
            while (!detener.IsCancellationRequested)
            {
                try
                {
                    using var alcance = fabrica.CreateScope();
                    var enviados = await alcance.ServiceProvider.GetRequiredService<IReporteTecnicoFlujo>().EnviarProgramadosAsync();
                    if (enviados > 0) logger.LogInformation("Reportes técnicos programados enviados: {Enviados}.", enviados);
                }
                catch (Exception ex)
                {
                    logger.LogError(ex, "Falló el envío de los reportes programados.");
                }
                await Task.Delay(TimeSpan.FromHours(1), detener);
            }
        }
        catch (OperationCanceledException)
        {
            // La aplicación se está deteniendo.
        }
    }
}
