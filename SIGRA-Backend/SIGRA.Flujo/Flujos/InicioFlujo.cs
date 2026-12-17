using SIGRA.Abstracciones.Dtos;
using SIGRA.Abstracciones.Flujo;
using SIGRA.Abstracciones.Interfaces.InterfacesDA;
using SIGRA.Flujo.Servicios;

namespace SIGRA.Flujo.Flujos;

// Pantalla de inicio: indicadores reales y pendientes, solo de los módulos que el rol puede consultar.
public class InicioFlujo(IInicioDA da, IAlertasDA alertas, IUsuarioDA usuarios, IRolPermisoDA permisos, TimeProvider reloj) : IInicioFlujo
{
    private const int Tickets = 2, Alquiler = 3, Contratos = 7, Giras = 8, Clientes = 10, Frecuencias = 11;

    public async Task<InicioDto> ObtenerAsync(int idUsuario)
    {
        var acceso = await AccesoUsuario.ObtenerAsync(usuarios, permisos, idUsuario);
        // El técnico solo ve su propio trabajo: sus boletas y sus giras, sin datos de contratos de la empresa.
        var tecnico = string.Compare(acceso.Rol, "Tecnico", System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.CompareOptions.IgnoreCase | System.Globalization.CompareOptions.IgnoreNonSpace) == 0;
        var d = await da.ObtenerIndicadoresAsync(tecnico ? idUsuario : null);
        var pendientes = (await alertas.ListarAsync()).Alertas
            .Where(a => acceso.Puede(a.IdModulo) &&
                (!tecnico || (a.IdModulo is Tickets or Giras && a.IdResponsable == idUsuario))).ToList();
        return new InicioDto
        {
            Actualizado = reloj.GetUtcNow().ToOffset(TimeSpan.FromHours(-6)).DateTime,
            Boletas = acceso.Puede(Tickets) ? new() { Abiertas = d.BoletasAbiertas, SinTecnico = d.BoletasSinTecnico, PrimeraBoleta = d.PrimeraBoleta, PrimerTecnico = d.PrimerTecnico } : null,
            Contratos = !tecnico && acceso.Puede(Alquiler, Contratos) ? new() { Vigentes = d.ContratosVigentes, PorVencer = d.ContratosPorVencer, Programados = d.ContratosProgramados, ClientesConContrato = d.ClientesConContrato } : null,
            Giras = acceso.Puede(Giras) ? new() { Pendientes = d.GirasPendientes, EnCurso = d.GirasEnCurso } : null,
            Facturacion = !tecnico && acceso.Puede(Contratos) ? new() { TotalMes = d.FacturadoMes, TotalMesUsd = d.FacturadoMesUsd, FacturasMes = d.FacturasMes, PagosPendientes = d.PagosPendientes, EquiposEnGarantia = d.EquiposEnGarantia } : null,
            Frecuencias = !tecnico && acceso.Puede(Frecuencias) ? new() { Vigentes = d.FrecuenciasVigentes, PorRenovar = d.FrecuenciasPorRenovar, Vencidas = d.FrecuenciasVencidas } : null,
            Clientes = !tecnico && acceso.Puede(Clientes) ? new() { Activos = d.ClientesActivos, ConContrato = d.ClientesConContrato, NuevosTrimestre = d.ClientesNuevosTrimestre } : null,
            Pendientes = pendientes.Take(6).ToList(),
            TotalPendientes = pendientes.Count,
        };
    }
}
