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
              -- Un contrato que ya tiene su renovación no está "por vencer": la continuidad ya está asegurada.
              AND NOT EXISTS (SELECT 1 FROM Contrato s WHERE s.IdContratoOrigen = c.IdContrato AND s.Estado <> 'Cancelado')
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
            SELECT CASE WHEN GROUPING(cat.Nombre) = 1 THEN 'TOTAL DEL INVENTARIO' ELSE cat.Nombre END AS [Categoría],
                   CASE WHEN GROUPING(e.NumeroSerie) = 0 THEN e.NumeroSerie WHEN GROUPING(cat.Nombre) = 0 THEN 'Subtotal de la categoría' ELSE '' END AS Equipo,
                   CASE WHEN GROUPING(e.NumeroSerie) = 0 THEN MAX(m.Marca + ' ' + m.Modelo) ELSE '' END AS Modelo,
                   SUM(e.Cantidad) AS Unidades, SUM(e.Cantidad * e.CostoCompra) AS [Valor en colones]
            FROM Equipo e INNER JOIN ModeloEquipo m ON m.IdModelo = e.IdModelo INNER JOIN CategoriaEquipo cat ON cat.IdCategoria = m.IdCategoria
            WHERE e.Estado <> 'Dado de baja' AND ISNULL(e.Propietario, '') <> 'Cliente'
            GROUP BY ROLLUP (cat.Nombre, e.NumeroSerie)
            HAVING COUNT(*) > 0
            ORDER BY GROUPING(cat.Nombre), cat.Nombre, GROUPING(e.NumeroSerie), e.NumeroSerie
            """,
        ["fallas"] = """
            SELECT te.NumeroSerie AS [Número de serie], MAX(te.Marca) AS Marca, MAX(te.Modelo) AS Modelo,
                   COUNT(DISTINCT v.IdTicket) AS [Veces en reparación], MAX(CONVERT(DATE, DATEADD(HOUR, -6, v.FechaRecepcion))) AS [Último ingreso]
            FROM TicketEquipo te INNER JOIN vw_TicketDetalle v ON v.IdTicket = te.IdTicket
            WHERE v.Activo = 1 AND v.EsReparacion = 1 AND CONVERT(DATE, DATEADD(HOUR, -6, v.FechaRecepcion)) BETWEEN @Desde AND @Hasta
            GROUP BY te.NumeroSerie
            ORDER BY [Veces en reparación] DESC, te.NumeroSerie
            """,
        ["historial-equipo"] = """
            SELECT x.Fecha, x.Origen, x.Detalle FROM (
                SELECT CONVERT(DATE, mv.Fecha) AS Fecha, 'Cambio de estado' AS Origen,
                       CONCAT(mv.TipoMovimiento, ': ', mv.EstadoNuevo, CASE WHEN mv.Observacion IS NULL THEN '' ELSE ' - ' + mv.Observacion END) AS Detalle
                FROM MovimientoInventario mv INNER JOIN Equipo e ON e.IdEquipo = mv.IdEquipo WHERE e.NumeroSerie = @Serie
                UNION ALL
                SELECT ce.FechaAsignacion, 'Contrato', CONCAT('Asignado al contrato CT-', RIGHT('0000' + CAST(ce.IdContrato AS VARCHAR(10)), 4), ' de ', cl.Empresa)
                FROM ContratoEquipo ce INNER JOIN Equipo e ON e.IdEquipo = ce.IdEquipo INNER JOIN Contrato c ON c.IdContrato = ce.IdContrato
                INNER JOIN Cliente cl ON cl.IdCliente = c.IdCliente WHERE e.NumeroSerie = @Serie
                UNION ALL
                SELECT ce.FechaDevolucion, 'Contrato', CONCAT('Devuelto del contrato CT-', RIGHT('0000' + CAST(ce.IdContrato AS VARCHAR(10)), 4))
                FROM ContratoEquipo ce INNER JOIN Equipo e ON e.IdEquipo = ce.IdEquipo WHERE e.NumeroSerie = @Serie AND ce.FechaDevolucion IS NOT NULL
                UNION ALL
                SELECT CONVERT(DATE, DATEADD(HOUR, -6, v.FechaRecepcion)), CASE WHEN v.EsReparacion = 1 THEN 'Reparación' ELSE 'Mantenimiento' END,
                       CONCAT('Boleta ', v.NumeroBoleta, ' - ', v.TipoServicio, ' (', v.Estado, '): ', te.Problema)
                FROM TicketEquipo te INNER JOIN vw_TicketDetalle v ON v.IdTicket = te.IdTicket WHERE te.NumeroSerie = @Serie
                UNION ALL
                SELECT cb.FechaCambio, 'Batería', CONCAT('Cambio de batería ', ISNULL(cb.NumeroSerieBateria, ''))
                FROM CambioBateria cb INNER JOIN Equipo e ON e.IdEquipo = cb.IdRadio WHERE e.NumeroSerie = @Serie
            ) x ORDER BY x.Fecha, x.Origen
            """,
        ["baterias"] = """
            SELECT x.FechaCambio AS [Fecha del cambio], x.Radio, x.Anterior AS [Batería anterior], x.Nueva AS [Batería nueva], x.Usuario AS [Registrado por]
            FROM (SELECT cb.IdCambioBateria, cb.FechaCambio, e.NumeroSerie AS Radio,
                         ISNULL(LAG(cb.NumeroSerieBateria) OVER (PARTITION BY cb.IdRadio ORDER BY cb.FechaCambio, cb.IdCambioBateria), 'Sin registro') AS Anterior,
                         ISNULL(cb.NumeroSerieBateria, 'Sin registro') AS Nueva, u.Nombre AS Usuario
                  FROM CambioBateria cb INNER JOIN Equipo e ON e.IdEquipo = cb.IdRadio INNER JOIN Usuario u ON u.IdUsuario = cb.IdUsuario) x
            WHERE x.FechaCambio BETWEEN @Desde AND @Hasta
            ORDER BY x.FechaCambio, x.Radio, x.IdCambioBateria
            """,
        ["baterias-proximas"] = """
            SELECT cl.Empresa AS Cliente, e.NumeroSerie AS [Número de serie], b.FechaCambio AS [Fecha de instalación],
                   DATEDIFF(DAY, dbo.fn_HoyCR(), DATEADD(MONTH, 12, b.FechaCambio)) AS [Días restantes],
                   CASE WHEN DATEADD(MONTH, 12, b.FechaCambio) <= dbo.fn_HoyCR() THEN 'Vencida' ELSE 'Próxima a vencer' END AS Estado
            FROM ContratoEquipo ce
            INNER JOIN Equipo e ON e.IdEquipo = ce.IdEquipo
            INNER JOIN Contrato c ON c.IdContrato = ce.IdContrato
            INNER JOIN Cliente cl ON cl.IdCliente = c.IdCliente
            CROSS APPLY (SELECT TOP 1 x.FechaCambio FROM CambioBateria x WHERE x.IdRadio = e.IdEquipo ORDER BY x.FechaCambio DESC, x.IdCambioBateria DESC) b
            WHERE ce.FechaDevolucion IS NULL AND DATEADD(MONTH, 11, b.FechaCambio) <= dbo.fn_HoyCR() AND (@Cliente IS NULL OR cl.Empresa = @Cliente)
            ORDER BY [Días restantes]
            """,
        ["frecuencias-vencer"] = """
            SELECT cl.Empresa AS Cliente, e.NumeroSerie AS Repetidora, s.Frecuencia, u.Nombre AS [Vendedor responsable], s.FechaVencimiento AS Vence,
                   DATEDIFF(DAY, dbo.fn_HoyCR(), s.FechaVencimiento) AS [Días restantes], s.Estado
            FROM SolicitudFrecuencia s INNER JOIN Cliente cl ON cl.IdCliente = s.IdCliente INNER JOIN Equipo e ON e.IdEquipo = s.IdEquipo
            INNER JOIN Usuario u ON u.IdUsuario = s.IdUsuario
            WHERE s.Estado IN ('Vigente', 'Por renovar') AND s.FechaVencimiento BETWEEN dbo.fn_HoyCR() AND DATEADD(MONTH, 6, dbo.fn_HoyCR())
            ORDER BY s.FechaVencimiento
            """,
        ["frecuencias-vencidas"] = """
            SELECT cl.Empresa AS Cliente, e.NumeroSerie AS Repetidora, s.Frecuencia, u.Nombre AS [Vendedor responsable], s.FechaVencimiento AS [Venció el],
                   DATEDIFF(DAY, s.FechaVencimiento, dbo.fn_HoyCR()) AS [Días vencida]
            FROM SolicitudFrecuencia s INNER JOIN Cliente cl ON cl.IdCliente = s.IdCliente INNER JOIN Equipo e ON e.IdEquipo = s.IdEquipo
            INNER JOIN Usuario u ON u.IdUsuario = s.IdUsuario
            WHERE s.Estado = 'Vencida'
              AND NOT EXISTS (SELECT 1 FROM SolicitudFrecuencia r WHERE r.IdSolicitudOrigen = s.IdSolicitud AND r.Estado <> 'Cancelada')
            ORDER BY s.FechaVencimiento
            """,
        ["giras-historial"] = """
            SELECT g.Nombre AS Gira, g.Tipo, CAST(g.FechaInicio AS DATE) AS Fecha, g.Estado,
                   ISNULL((SELECT STRING_AGG(u.Nombre, ', ') FROM GiraTecnico gt INNER JOIN Usuario u ON u.IdUsuario = gt.IdUsuario WHERE gt.IdGira = g.IdGira), '') AS [Técnicos],
                   (SELECT COUNT(*) FROM GiraCliente gc WHERE gc.IdGira = g.IdGira) AS Clientes
            FROM Gira g WHERE g.Estado IN ('En curso', 'Cerrada') AND CAST(g.FechaInicio AS DATE) BETWEEN @Desde AND @Hasta
            ORDER BY g.FechaInicio
            """,
        ["giras-productividad"] = """
            SELECT u.Nombre AS [Técnico], COUNT(DISTINCT g.IdGira) AS Giras,
                   (SELECT COUNT(*) FROM GiraCliente gc INNER JOIN Gira g2 ON g2.IdGira = gc.IdGira WHERE gc.IdTecnicoResponsable = u.IdUsuario AND gc.FechaLlegada IS NOT NULL AND CAST(g2.FechaInicio AS DATE) BETWEEN @Desde AND @Hasta) AS [Clientes visitados]
            FROM Usuario u INNER JOIN Rol r ON r.IdRol = u.IdRol AND r.Nombre = N'Técnico'
            LEFT JOIN GiraTecnico gt ON gt.IdUsuario = u.IdUsuario
            LEFT JOIN Gira g ON g.IdGira = gt.IdGira AND g.Estado IN ('En curso', 'Cerrada') AND CAST(g.FechaInicio AS DATE) BETWEEN @Desde AND @Hasta
            WHERE u.Activo = 1 GROUP BY u.IdUsuario, u.Nombre ORDER BY Giras DESC, u.Nombre
            """,
        ["giras-cobertura"] = """
            SELECT c.Empresa AS Cliente, ISNULL(CONVERT(VARCHAR(10), MAX(gc.FechaLlegada), 103), 'Nunca') AS [Última visita],
                   ISNULL(CAST(DATEDIFF(DAY, MAX(gc.FechaLlegada), dbo.fn_HoyCR()) AS VARCHAR(10)), '-') AS [Días sin visita]
            FROM Cliente c LEFT JOIN GiraCliente gc ON gc.IdCliente = c.IdCliente AND gc.FechaLlegada IS NOT NULL
            WHERE c.Activo = 1 GROUP BY c.IdCliente, c.Empresa ORDER BY CASE WHEN MAX(gc.FechaLlegada) IS NULL THEN 0 ELSE 1 END, MAX(gc.FechaLlegada), c.Empresa
            """,
        ["giras-cumplimiento"] = """
            SELECT FORMAT(g.FechaInicio, 'MM/yyyy') AS Mes, COUNT(*) AS Planificadas, SUM(CASE WHEN g.Estado = 'Cerrada' THEN 1 ELSE 0 END) AS Ejecutadas,
                   CAST(100.0 * SUM(CASE WHEN g.Estado = 'Cerrada' THEN 1 ELSE 0 END) / COUNT(*) AS DECIMAL(5,1)) AS [% de cumplimiento]
            FROM Gira g WHERE g.Estado <> 'Cancelada' AND g.Tipo <> 'Express' AND CAST(g.FechaInicio AS DATE) BETWEEN @Desde AND @Hasta
            GROUP BY FORMAT(g.FechaInicio, 'MM/yyyy'), YEAR(g.FechaInicio), MONTH(g.FechaInicio) ORDER BY YEAR(g.FechaInicio), MONTH(g.FechaInicio)
            """,
        ["prospectos"] = """
            SELECT p.Empresa, p.Estado, p.FechaIngreso AS Ingreso, ISNULL(u.Nombre, 'Sin asignar') AS Vendedor, ISNULL(p.Sector, '') AS Sector, ISNULL(p.Fuente, '') AS Fuente
            FROM Prospecto p LEFT JOIN Usuario u ON u.IdUsuario = p.IdVendedor
            WHERE p.FechaIngreso BETWEEN @Desde AND @Hasta
            ORDER BY p.FechaIngreso
            """,
    };

    public async Task<TablaInformeDto> ConsultarAsync(string clave, DateOnly? desde, DateOnly? hasta, string? numeroSerie, int idUsuario, string? cliente = null)
    {
        using var c = factory.CrearConexion();
        var parametros = new DynamicParameters();
        parametros.Add("Desde", desde?.ToDateTime(TimeOnly.MinValue), DbType.Date);
        parametros.Add("Hasta", hasta?.ToDateTime(TimeOnly.MinValue), DbType.Date);
        parametros.Add("Serie", numeroSerie);
        parametros.Add("Cliente", cliente);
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
