using System.Data;
using System.Globalization;
using Dapper;
using SIGRA.Abstracciones.Conexion;
using SIGRA.Abstracciones.Dtos;
using SIGRA.Abstracciones.Interfaces.InterfacesDA;

namespace SIGRA.DA.Repositorios;

// Consultas de los informes. Los alias de cada columna son los encabezados del documento.
public class InformesDA(IConexionFactory factory) : IInformesDA
{
    private static readonly CultureInfo Cultura = CultureInfo.GetCultureInfo("es-CR");
    private const string FechaTicket = "CONVERT(DATE, DATEADD(HOUR, -6, v.FechaRecepcion))";

    private static readonly Dictionary<string, string> Consultas = new()
    {
        ["contratos-vencer"] = """
            SELECT CONCAT('CT-', RIGHT('0000' + CAST(c.IdContrato AS VARCHAR(10)), 4)) AS Contrato, cl.Empresa AS Cliente, c.Estado,
                   c.FechaVencimiento AS Vence, c.Moneda, c.MontoMensual AS [Monto mensual], ISNULL(u.Nombre, '') AS Vendedor
            FROM Contrato c INNER JOIN Cliente cl ON cl.IdCliente = c.IdCliente LEFT JOIN Usuario u ON u.IdUsuario = c.IdVendedor
            WHERE c.Estado NOT IN ('Borrador', 'Cancelado') AND c.FechaVencimiento BETWEEN @Desde AND @Hasta
            ORDER BY c.FechaVencimiento
            """,
        ["facturacion"] = """
            SELECT f.NumeroFactura AS Factura, f.Fecha, cl.Empresa AS Cliente, f.Tipo, f.Moneda, f.Total,
                   CASE WHEN f.Estado = 'Anulada' THEN 'Anulada' WHEN f.EstadoCobro = 'Vencida' THEN 'Irregular' ELSE f.EstadoCobro END AS Cobro
            FROM Factura f INNER JOIN Cliente cl ON cl.IdCliente = f.IdCliente
            WHERE f.Fecha BETWEEN @Desde AND @Hasta
            ORDER BY f.Fecha, f.IdFactura
            """,
        ["bitacora-tickets"] = $"""
            SELECT v.NumeroBoleta AS Boleta, {FechaTicket} AS Ingreso, v.Empresa AS Cliente, v.TipoServicio AS Servicio,
                   ISNULL(v.Tecnico, 'Sin asignar') AS [Técnico], v.Estado
            FROM vw_TicketDetalle v WHERE v.Activo = 1 AND {FechaTicket} BETWEEN @Desde AND @Hasta
            ORDER BY v.NumeroBoleta
            """,
        ["mis-tickets"] = $"""
            SELECT v.NumeroBoleta AS Boleta, {FechaTicket} AS Ingreso, v.Empresa AS Cliente, v.TipoServicio AS Servicio, v.Estado
            FROM vw_TicketDetalle v WHERE v.Activo = 1 AND v.IdTecnicoAsignado = @IdUsuario AND {FechaTicket} BETWEEN @Desde AND @Hasta
            ORDER BY v.NumeroBoleta
            """,
        ["carga-tecnicos"] = $"""
            SELECT ISNULL(v.Tecnico, 'Sin asignar') AS [Técnico], COUNT(*) AS Boletas,
                   SUM(CASE WHEN v.Estado IN ('Creada', 'Asignada', 'En proceso') THEN 1 ELSE 0 END) AS Abiertas,
                   SUM(CASE WHEN v.Estado = 'Cerrada' THEN 1 ELSE 0 END) AS Cerradas
            FROM vw_TicketDetalle v WHERE v.Activo = 1 AND {FechaTicket} BETWEEN @Desde AND @Hasta
            GROUP BY v.Tecnico ORDER BY Boletas DESC
            """,
        ["valorizacion"] = """
            SELECT cat.Nombre AS [Categoría], m.Marca, m.Modelo, SUM(e.Cantidad) AS Unidades, SUM(e.Cantidad * e.CostoCompra) AS [Valor en colones]
            FROM Equipo e INNER JOIN ModeloEquipo m ON m.IdModelo = e.IdModelo INNER JOIN CategoriaEquipo cat ON cat.IdCategoria = m.IdCategoria
            WHERE e.Estado <> 'Dado de baja' AND ISNULL(e.Propietario, '') <> 'Cliente'
            GROUP BY cat.Nombre, m.Marca, m.Modelo
            ORDER BY cat.Nombre, m.Marca, m.Modelo
            """,
        ["fallas"] = """
            SELECT te.Marca, te.Modelo, te.Tipo, COUNT(*) AS [Ingresos al taller], COUNT(DISTINCT te.NumeroSerie) AS [Equipos distintos]
            FROM TicketEquipo te INNER JOIN vw_TicketDetalle v ON v.IdTicket = te.IdTicket
            WHERE v.Activo = 1 AND v.EsReparacion = 1 AND CONVERT(DATE, DATEADD(HOUR, -6, v.FechaRecepcion)) BETWEEN @Desde AND @Hasta
            GROUP BY te.Marca, te.Modelo, te.Tipo
            ORDER BY [Ingresos al taller] DESC, te.Marca, te.Modelo
            """,
        ["historial-equipo"] = """
            SELECT x.Fecha, x.Origen, x.Detalle FROM (
                SELECT CONVERT(DATE, mv.Fecha) AS Fecha, 'Inventario' AS Origen,
                       CONCAT(mv.TipoMovimiento, ': ', mv.EstadoNuevo, CASE WHEN mv.Observacion IS NULL THEN '' ELSE ' - ' + mv.Observacion END) AS Detalle
                FROM MovimientoInventario mv INNER JOIN Equipo e ON e.IdEquipo = mv.IdEquipo WHERE e.NumeroSerie = @Serie
                UNION ALL
                SELECT CONVERT(DATE, DATEADD(HOUR, -6, v.FechaRecepcion)), 'Taller',
                       CONCAT('Boleta ', v.NumeroBoleta, ' - ', v.TipoServicio, ' (', v.Estado, '): ', te.Problema)
                FROM TicketEquipo te INNER JOIN vw_TicketDetalle v ON v.IdTicket = te.IdTicket WHERE te.NumeroSerie = @Serie
                UNION ALL
                SELECT cb.FechaCambio, 'Batería', CONCAT('Cambio de batería ', ISNULL(cb.NumeroSerieBateria, ''))
                FROM CambioBateria cb INNER JOIN Equipo e ON e.IdEquipo = cb.IdRadio WHERE e.NumeroSerie = @Serie
            ) x ORDER BY x.Fecha DESC
            """,
        ["baterias"] = """
            SELECT cb.FechaCambio AS [Fecha del cambio], e.NumeroSerie AS Radio, ISNULL(cb.NumeroSerieBateria, '') AS [Batería nueva], u.Nombre AS [Registrado por]
            FROM CambioBateria cb INNER JOIN Equipo e ON e.IdEquipo = cb.IdRadio INNER JOIN Usuario u ON u.IdUsuario = cb.IdUsuario
            WHERE cb.FechaCambio BETWEEN @Desde AND @Hasta
            ORDER BY cb.FechaCambio, e.NumeroSerie
            """,
        ["baterias-proximas"] = """
            SELECT e.NumeroSerie AS Radio, cl.Empresa AS Cliente, b.FechaCambio AS [Último cambio], DATEADD(MONTH, 12, b.FechaCambio) AS Vence,
                   CASE WHEN DATEADD(MONTH, 12, b.FechaCambio) <= dbo.fn_HoyCR() THEN 'Vencida' ELSE 'Próxima a vencer' END AS Estado
            FROM ContratoEquipo ce
            INNER JOIN Equipo e ON e.IdEquipo = ce.IdEquipo
            INNER JOIN Contrato c ON c.IdContrato = ce.IdContrato
            INNER JOIN Cliente cl ON cl.IdCliente = c.IdCliente
            CROSS APPLY (SELECT TOP 1 x.FechaCambio FROM CambioBateria x WHERE x.IdRadio = e.IdEquipo ORDER BY x.FechaCambio DESC, x.IdCambioBateria DESC) b
            WHERE ce.FechaDevolucion IS NULL AND DATEADD(MONTH, 11, b.FechaCambio) <= dbo.fn_HoyCR()
            ORDER BY Vence
            """,
        ["frecuencias-vencer"] = """
            SELECT cl.Empresa AS Cliente, e.NumeroSerie AS Repetidora, s.Frecuencia, s.FechaVencimiento AS Vence,
                   DATEDIFF(DAY, dbo.fn_HoyCR(), s.FechaVencimiento) AS [Días restantes], s.Estado
            FROM SolicitudFrecuencia s INNER JOIN Cliente cl ON cl.IdCliente = s.IdCliente INNER JOIN Equipo e ON e.IdEquipo = s.IdEquipo
            WHERE s.Estado IN ('Vigente', 'Por renovar') AND s.FechaVencimiento BETWEEN dbo.fn_HoyCR() AND DATEADD(MONTH, 6, dbo.fn_HoyCR())
            ORDER BY s.FechaVencimiento
            """,
        ["frecuencias-vencidas"] = """
            SELECT cl.Empresa AS Cliente, e.NumeroSerie AS Repetidora, s.Frecuencia, s.FechaVencimiento AS [Venció el],
                   DATEDIFF(DAY, s.FechaVencimiento, dbo.fn_HoyCR()) AS [Días vencida]
            FROM SolicitudFrecuencia s INNER JOIN Cliente cl ON cl.IdCliente = s.IdCliente INNER JOIN Equipo e ON e.IdEquipo = s.IdEquipo
            WHERE s.Estado = 'Vencida'
            ORDER BY s.FechaVencimiento
            """,
        ["prospectos"] = """
            SELECT p.Empresa, p.Estado, p.FechaIngreso AS Ingreso, ISNULL(u.Nombre, 'Sin asignar') AS Vendedor, ISNULL(p.Sector, '') AS Sector, ISNULL(p.Fuente, '') AS Fuente
            FROM Prospecto p LEFT JOIN Usuario u ON u.IdUsuario = p.IdVendedor
            WHERE p.FechaIngreso BETWEEN @Desde AND @Hasta
            ORDER BY p.FechaIngreso
            """,
    };

    public async Task<TablaInformeDto> ConsultarAsync(string clave, DateOnly? desde, DateOnly? hasta, string? numeroSerie, int idUsuario)
    {
        using var c = factory.CrearConexion();
        var parametros = new DynamicParameters();
        parametros.Add("Desde", desde?.ToDateTime(TimeOnly.MinValue), DbType.Date);
        parametros.Add("Hasta", hasta?.ToDateTime(TimeOnly.MinValue), DbType.Date);
        parametros.Add("Serie", numeroSerie);
        parametros.Add("IdUsuario", idUsuario);
        var tabla = new TablaInformeDto();
        foreach (IDictionary<string, object> fila in await c.QueryAsync(Consultas[clave], parametros))
        {
            if (tabla.Columnas.Count == 0) tabla.Columnas.AddRange(fila.Keys);
            tabla.Filas.Add(fila.Values.Select(Texto).ToList());
        }
        return tabla;
    }

    private static string Texto(object? valor) => valor switch
    {
        null => "-",
        DateTime f => f.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture),
        DateOnly f => f.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture),
        decimal d => d.ToString("N2", Cultura),
        _ => Convert.ToString(valor, Cultura) ?? ""
    };

    public async Task<bool> ExisteEquipoAsync(string numeroSerie)
    {
        using var c = factory.CrearConexion();
        return await c.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Equipo WHERE NumeroSerie = @numeroSerie", new { numeroSerie }) > 0;
    }

    public async Task GuardarAsync(int idUsuario, string clave, string titulo, string periodo, string formato, ArchivoExportadoDto archivo)
    {
        using var c = factory.CrearConexion();
        await c.ExecuteAsync(
            """
            INSERT INTO InformeGenerado (IdUsuario, Clave, Titulo, Periodo, Formato, NombreArchivo, TipoContenido, Contenido)
            VALUES (@idUsuario, @clave, @titulo, @periodo, @formato, @Nombre, @TipoContenido, @Contenido)
            """, new { idUsuario, clave, titulo, periodo, formato, archivo.Nombre, archivo.TipoContenido, archivo.Contenido });
    }

    public async Task<List<InformeGeneradoDto>> ListarAsync(int idUsuario)
    {
        using var c = factory.CrearConexion();
        return (await c.QueryAsync<InformeGeneradoDto>(
            "SELECT TOP 8 IdInforme, Titulo, Periodo, Formato, DATEADD(HOUR, -6, Fecha) AS Fecha FROM InformeGenerado WHERE IdUsuario = @idUsuario ORDER BY IdInforme DESC",
            new { idUsuario })).ToList();
    }

    public async Task<ArchivoExportadoDto?> ObtenerArchivoAsync(int idInforme, int idUsuario)
    {
        using var c = factory.CrearConexion();
        return await c.QuerySingleOrDefaultAsync<ArchivoExportadoDto>(
            "SELECT NombreArchivo AS Nombre, TipoContenido, Contenido FROM InformeGenerado WHERE IdInforme = @idInforme AND IdUsuario = @idUsuario",
            new { idInforme, idUsuario });
    }
}
