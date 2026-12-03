using System.Globalization;
using System.Text;
using SIGRA.Abstracciones.Dtos;
using SIGRA.Abstracciones.Excepciones;

namespace SIGRA.Flujo.Servicios;

// Reportes de varias secciones (dashboard técnico). Los gráficos se dibujan como barras a partir de los mismos datos de la tabla.
public partial class ExportacionService
{
    public ArchivoExportadoDto Reporte(string titulo, string subtitulo, IReadOnlyList<SeccionReporteDto> secciones, string formato, string nombre)
    {
        if (secciones.Count == 0 || secciones.Any(s => s.Columnas.Count == 0 || s.Filas.Any(f => f.Count != s.Columnas.Count)))
            throw new ReglaNegocioException("El documento no tiene una estructura válida.");
        return formato.ToLowerInvariant() switch
        {
            "pdf" => new() { Contenido = PdfReporte(titulo, subtitulo, secciones), TipoContenido = "application/pdf", Nombre = nombre + ".pdf" },
            "excel" or "xlsx" => new() { Contenido = Excel(secciones), TipoContenido = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", Nombre = nombre + ".xlsx" },
            _ => throw new ReglaNegocioException("Seleccione PDF o Excel para exportar.")
        };
    }

    // Excel admite 31 caracteres por hoja, sin ciertos símbolos y sin nombres repetidos.
    private static List<string> NombresDeHoja(IReadOnlyList<SeccionReporteDto> hojas)
    {
        var usados = new List<string>();
        foreach (var hoja in hojas)
        {
            var limpio = new string(hoja.Titulo.Where(c => !"[]:*?/\\".Contains(c)).ToArray()).Trim();
            if (limpio.Length == 0) limpio = "Hoja";
            if (limpio.Length > 31) limpio = limpio[..31].Trim();
            var nombre = limpio;
            for (var n = 2; usados.Contains(nombre, StringComparer.OrdinalIgnoreCase); n++) nombre = limpio[..Math.Min(limpio.Length, 28)] + " " + n;
            usados.Add(nombre);
        }
        return usados;
    }

    private static byte[] PdfReporte(string titulo, string subtitulo, IReadOnlyList<SeccionReporteDto> secciones)
    {
        const double ancho = 595, alto = 842, margen = 32;
        var paginas = new List<StringBuilder>();
        StringBuilder pagina = null!;
        double y = 0;
        static string N(double n) => n.ToString("0.##", CultureInfo.InvariantCulture);
        static string Escapar(string s) => s.Replace("\\", "\\\\").Replace("(", "\\(").Replace(")", "\\)").Replace("₡", "CRC");
        void Texto(double x, double filaY, string texto, bool negrita = false, double tamano = 9)
            => pagina.Append($"BT /{(negrita ? "F2" : "F1")} {N(tamano)} Tf 0.16 0.2 0.16 rg 1 0 0 1 {N(x)} {N(filaY)} Tm ({Escapar(texto)}) Tj ET\n");
        void Rectangulo(double x, double filaY, double w, double h, string color) => pagina.Append($"{color} rg {N(x)} {N(filaY)} {N(w)} {N(h)} re f\n");
        void NuevaPagina() { pagina = new StringBuilder(); paginas.Add(pagina); Marca(pagina, ancho, alto); y = alto - 64; }
        void Asegurar(double necesario) { if (y - necesario < 45) NuevaPagina(); }

        NuevaPagina();
        Texto(margen, y, titulo, true, 16); y -= 18;
        Texto(margen, y, subtitulo); y -= 26;

        foreach (var seccion in secciones)
        {
            Asegurar(80);
            Texto(margen, y, seccion.Titulo, true, 12); y -= 18;
            if (seccion.Filas.Count == 0) { Texto(margen, y, "Sin datos en el periodo."); y -= 24; continue; }

            if (seccion.Grafico)
            {
                var valores = seccion.Filas.Select(f => double.TryParse(f[1], NumberStyles.Number, CultureInfo.InvariantCulture, out var v) ? v : 0).ToList();
                var maximo = Math.Max(1, valores.Max());
                for (var i = 0; i < seccion.Filas.Count; i++)
                {
                    Asegurar(16);
                    Texto(margen, y, Envolver(seccion.Filas[i][0], 150)[0]);
                    var largo = valores[i] / maximo * 300;
                    if (largo > 0) Rectangulo(margen + 160, y - 2, largo, 10, "0.184 0.49 0.157");
                    Texto(margen + 166 + largo, y, seccion.Filas[i][1], true);
                    y -= 16;
                }
                y -= 8;
            }

            var celda = (ancho - margen * 2) / seccion.Columnas.Count;
            void Encabezado()
            {
                Rectangulo(margen, y - 7, ancho - margen * 2, 20, "0.918 0.965 0.91");
                for (var c = 0; c < seccion.Columnas.Count; c++) Texto(margen + 4 + c * celda, y, seccion.Columnas[c], true);
                y -= 24;
            }
            Asegurar(50);
            Encabezado();
            foreach (var fila in seccion.Filas)
            {
                var celdas = fila.Select(t => Envolver(t, celda - 10)).ToArray();
                var altura = celdas.Max(c => c.Count) * 12 + 6;
                if (y - altura < 45) { NuevaPagina(); Encabezado(); }
                for (var l = 0; l < celdas.Max(c => c.Count); l++)
                {
                    for (var c = 0; c < celdas.Length; c++) if (l < celdas[c].Count) Texto(margen + 4 + c * celda, y, celdas[c][l]);
                    y -= 12;
                }
                y -= 6;
            }
            y -= 14;
        }
        for (var p = 0; p < paginas.Count; p++) { pagina = paginas[p]; Texto(margen, 22, $"RADIFAX | Página {p + 1} de {paginas.Count}", false, 8); }
        return Ensamblar(paginas, ancho, alto);
    }
}
