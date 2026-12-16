using System.Net;
using System.Text;
using System.Text.RegularExpressions;

namespace SIGRA.DA.Servicios;

/// <summary>
/// Diseño común de los correos de SIGRA: encabezado verde con el nombre del sistema, tarjeta blanca, botón para los enlaces
/// y pie con el aviso de mensaje automático. Los flujos siguen enviando solo el contenido (párrafos y enlaces); aquí se le da el estilo.
/// Usa únicamente estilos en línea y tablas, que es lo que soportan Outlook, Hotmail y Gmail.
/// </summary>
public static class PlantillaCorreo
{
    private const string Verde = "#2F7D28";
    private const string VerdeClaro = "#5EB453";
    private const string VerdeSuave = "#EAF6E8";
    private const string Carbon = "#323232";
    private const string Gris = "#6E6E6E";
    private const string Borde = "#E3E3E3";

    private const RegexOptions Opciones = RegexOptions.IgnoreCase | RegexOptions.Singleline | RegexOptions.Compiled;
    private static readonly Regex ParrafoConEnlace = new(@"<p>\s*<a\s+href=""([^""]+)""[^>]*>(.*?)</a>\s*</p>", Opciones);
    private static readonly Regex ParrafoSimple = new(@"<p>", Opciones);
    private static readonly Regex EnlaceSinEstilo = new(@"<a\s+(?![^>]*\bstyle\s*=)", Opciones);
    private static readonly Regex EnlaceConTexto = new(@"<a\s+[^>]*href=""([^""]+)""[^>]*>(.*?)</a>", Opciones);
    private static readonly Regex SaltoDeLinea = new(@"</p>|<br\s*/?>", Opciones);
    private static readonly Regex Etiquetas = new(@"<[^>]+>", Opciones);

    /// <summary>Envuelve el contenido en el diseño de SIGRA. Si ya viene como documento HTML completo, lo deja igual.</summary>
    public static string Envolver(string asunto, string cuerpoHtml)
    {
        if (cuerpoHtml.Contains("<html", StringComparison.OrdinalIgnoreCase)) return cuerpoHtml;

        // Un párrafo que solo contiene un enlace se convierte en botón (recuperación de contraseña, encuesta...).
        var contenido = ParrafoConEnlace.Replace(cuerpoHtml, m => Boton(m.Groups[1].Value, m.Groups[2].Value));
        contenido = ParrafoSimple.Replace(contenido, $"<p style=\"margin:0 0 16px;font-size:15px;line-height:1.6;color:{Carbon};\">");
        contenido = EnlaceSinEstilo.Replace(contenido, $"<a style=\"color:{Verde};\" ");

        var sb = new StringBuilder();
        sb.Append("<!DOCTYPE html><html lang=\"es\"><head><meta charset=\"utf-8\">");
        sb.Append("<meta name=\"viewport\" content=\"width=device-width,initial-scale=1\">");
        sb.Append("<title>").Append(WebUtility.HtmlEncode(asunto)).Append("</title></head>");
        sb.Append($"<body style=\"margin:0;padding:0;background:#F4F6F4;font-family:'Segoe UI',Helvetica,Arial,sans-serif;color:{Carbon};\">");
        sb.Append("<table role=\"presentation\" width=\"100%\" cellpadding=\"0\" cellspacing=\"0\" border=\"0\" style=\"background:#F4F6F4;\"><tr>");
        sb.Append("<td align=\"center\" style=\"padding:24px 12px;\">");
        sb.Append($"<table role=\"presentation\" width=\"600\" cellpadding=\"0\" cellspacing=\"0\" border=\"0\" style=\"width:100%;max-width:600px;background:#FFFFFF;border:1px solid {Borde};border-radius:12px;\">");

        // Encabezado
        sb.Append($"<tr><td style=\"background:{Verde};border-bottom:4px solid {VerdeClaro};border-radius:12px 12px 0 0;padding:22px 32px;\">");
        sb.Append("<div style=\"font-size:26px;font-weight:bold;letter-spacing:3px;color:#FFFFFF;\">SIGRA</div>");
        sb.Append($"<div style=\"font-size:12px;color:{VerdeSuave};margin-top:3px;\">Sistema integral de gestión Radifax</div>");
        sb.Append("</td></tr>");

        // Título y contenido
        sb.Append("<tr><td style=\"padding:28px 32px 6px;\">");
        sb.Append($"<h1 style=\"margin:0;font-size:20px;line-height:1.3;color:{Carbon};\">").Append(WebUtility.HtmlEncode(asunto)).Append("</h1>");
        sb.Append("</td></tr>");
        sb.Append("<tr><td style=\"padding:14px 32px 12px;\">").Append(contenido).Append("</td></tr>");

        // Pie
        sb.Append($"<tr><td style=\"background:#F6FAF5;border-top:1px solid {Borde};border-radius:0 0 12px 12px;padding:18px 32px;\">");
        sb.Append($"<p style=\"margin:0;font-size:12px;line-height:1.6;color:{Gris};\">Este es un mensaje automático de SIGRA. Por favor no responda a este correo.</p>");
        sb.Append($"<p style=\"margin:4px 0 0;font-size:12px;line-height:1.6;color:{Gris};\">Radifax · © ").Append(DateTime.UtcNow.Year).Append("</p>");
        sb.Append("</td></tr></table></td></tr></table></body></html>");
        return sb.ToString();
    }

    /// <summary>Versión de solo texto del mismo mensaje, para los clientes de correo que no muestran HTML.</summary>
    public static string TextoPlano(string cuerpoHtml)
    {
        var texto = EnlaceConTexto.Replace(cuerpoHtml, m => $"{Etiquetas.Replace(m.Groups[2].Value, "")}: {m.Groups[1].Value}");
        texto = SaltoDeLinea.Replace(texto, "\n");
        texto = WebUtility.HtmlDecode(Etiquetas.Replace(texto, ""));
        var lineas = texto.Split('\n').Select(l => l.Trim()).Where(l => l.Length > 0);
        return string.Join("\n\n", lineas);
    }

    private static string Boton(string url, string texto) =>
        "<table role=\"presentation\" cellpadding=\"0\" cellspacing=\"0\" border=\"0\" style=\"margin:8px 0 18px;\"><tr>" +
        $"<td style=\"background:{Verde};border-radius:8px;\"><a href=\"{url}\" style=\"display:inline-block;padding:13px 28px;font-size:15px;font-weight:bold;color:#FFFFFF;text-decoration:none;\">{texto}</a></td>" +
        "</tr></table>" +
        $"<p style=\"margin:0 0 16px;font-size:12px;line-height:1.5;color:{Gris};\">Si el botón no funciona, copie y pegue este enlace en su navegador:<br><span style=\"word-break:break-all;\">{url}</span></p>";
}
