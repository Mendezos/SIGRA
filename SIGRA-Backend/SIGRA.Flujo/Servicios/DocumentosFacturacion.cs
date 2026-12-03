using System.Globalization;
using SIGRA.Abstracciones.Dtos;
using SIGRA.Abstracciones.Excepciones;
using SIGRA.Abstracciones.Servicios;

namespace SIGRA.Flujo.Servicios;

// PDF de una factura o de una nota de crédito (documento interno; no sustituye al comprobante electrónico).
public static class DocumentosFacturacion
{
    private static readonly CultureInfo Cultura = CultureInfo.GetCultureInfo("es-CR");
    private const string Aviso = "Documento interno de Radifax. No sustituye el comprobante electrónico.";

    private static string Monto(decimal valor, string moneda = "CRC") => (moneda == "USD" ? "USD " : "CRC ") + valor.ToString("N2", Cultura);
    private static string Dia(DateOnly fecha) => fecha.ToString("dd/MM/yyyy", CultureInfo.InvariantCulture);
    private static IReadOnlyList<string> Fila(params string[] v) => v;

    private static SeccionReporteDto Datos(string titulo, params (string, string)[] pares) => new()
    {
        Titulo = titulo, Columnas = { "Dato", "Información" },
        Filas = pares.Select(p => Fila(p.Item1, string.IsNullOrWhiteSpace(p.Item2) ? "Sin registro" : p.Item2)).ToList()
    };

    public static ArchivoExportadoDto Factura(IExportacionService exportacion, FacturaDto? f)
    {
        if (f is null) throw new ReglaNegocioException("La factura no existe.");
        var secciones = new List<SeccionReporteDto>
        {
            Datos("Cliente", ("Cliente", f.Cliente), ("Correo", f.CorreoCliente), ("Tipo", f.Tipo), ("Estado de cobro", f.EstadoCobro)),
            new()
            {
                Titulo = "Detalle", Columnas = { "Descripción", "Cantidad", "Precio unitario", "Total" },
                Filas = f.Lineas.Select(l => Fila(l.Descripcion, l.Cantidad.ToString("0.##", Cultura), Monto(l.PrecioUnitario), Monto(l.Total))).ToList()
            },
            Datos("Totales", ("Subtotal", Monto(f.Subtotal)), ("Impuesto (13%)", Monto(f.Impuesto)), ("TOTAL", Monto(f.Total))),
        };
        if (f.EstadoCobro == "Irregular")
            secciones.Add(Datos("Cobro irregular", ("Motivo", f.MotivoIrregularidad), ("Monto pendiente", f.MontoPendiente is null ? "" : Monto(f.MontoPendiente.Value))));
        return exportacion.Reporte($"RADIFAX - Factura {f.Numero}", $"Emitida el {Dia(f.FechaEmision)}. {Aviso}", secciones, "pdf", "factura-" + f.Numero);
    }

    public static ArchivoExportadoDto Nota(IExportacionService exportacion, NotaCreditoDto? n)
    {
        if (n is null) throw new ReglaNegocioException("La nota de crédito no existe.");
        var secciones = new List<SeccionReporteDto>
        {
            Datos("Cliente y factura", ("Cliente", n.Cliente), ("Factura", n.Factura), ("Total de la factura", Monto(n.FacturaTotal, n.FacturaMoneda))),
            Datos("Ajuste", ("Motivo", n.Motivo), ("Monto de la nota", Monto(n.Monto, n.FacturaMoneda)),
                ("Saldo tras el ajuste", Monto(Math.Max(0, n.FacturaTotal - n.Monto), n.FacturaMoneda)), ("Registrada por", n.UsuarioRegistra)),
        };
        return exportacion.Reporte($"RADIFAX - Nota de crédito {n.Numero}", $"Emitida el {Dia(n.FechaEmision)}. {Aviso}", secciones, "pdf", "nota-credito-" + n.Numero);
    }
}
