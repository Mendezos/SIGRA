using SIGRA.Abstracciones.Flujo;

namespace SIGRA.API.Servicios;

// AIA-005 y AIA-007: revisa cada cierto tiempo las fallas repetidas por serie y los clientes con muchos reportes, y avisa a los
// responsables. Las reglas (umbral, período, activa o no) las configura el administrador, y cada aviso se crea una sola vez,
// por lo que repetir la revisión o reiniciar la API no duplica avisos. No cambia datos del negocio: solo avisa.
public class AiaDeteccionHostedService : BackgroundService
{
    private static readonly TimeSpan EsperaInicial = TimeSpan.FromSeconds(45);

    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<AiaDeteccionHostedService> _logger;
    private readonly TimeSpan _intervalo;

    public AiaDeteccionHostedService(IServiceScopeFactory scopeFactory, IConfiguration configuracion, ILogger<AiaDeteccionHostedService> logger)
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
        var minutos = configuracion.GetValue<int?>("Aia:IntervaloMinutosDeteccion") ?? 60;
        _intervalo = TimeSpan.FromMinutes(Math.Max(1, minutos));
    }

    protected override async Task ExecuteAsync(CancellationToken detener)
    {
        try
        {
            await Task.Delay(EsperaInicial, detener);

            while (!detener.IsCancellationRequested)
            {
                try
                {
                    using var scope = _scopeFactory.CreateScope();
                    var flujo = scope.ServiceProvider.GetRequiredService<IAiaFlujo>();
                    var r = await flujo.EjecutarDeteccionesAsync();

                    if ((r.Fallas?.Nuevos ?? 0) > 0 || (r.Clientes?.Nuevos ?? 0) > 0)
                        _logger.LogInformation("Agente de IA: {Fallas} avisos nuevos de fallas repetidas y {Clientes} de clientes con muchos reportes.",
                            r.Fallas?.Nuevos ?? 0, r.Clientes?.Nuevos ?? 0);
                    foreach (var error in r.Errores) _logger.LogError("Agente de IA: falló una detección. {Error}", error);
                }
                catch (Exception ex) when (ex is not OperationCanceledException)
                {
                    _logger.LogError(ex, "Falló la revisión automática del agente de IA.");
                }

                await Task.Delay(_intervalo, detener);
            }
        }
        catch (OperationCanceledException)
        {
            // La API se está deteniendo.
        }
    }
}
