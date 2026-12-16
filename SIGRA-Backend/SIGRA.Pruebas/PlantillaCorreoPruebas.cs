using SIGRA.DA.Servicios;

namespace SIGRA.Pruebas;

// El diseño de los correos: todos salen con el encabezado de SIGRA y los enlaces de acción como botón.
public class PlantillaCorreoPruebas
{
    [Fact]
    public void Envolver_agrega_encabezado_titulo_y_pie()
    {
        var html = PlantillaCorreo.Envolver("Su cuenta fue desbloqueada", "<p>Hola Ana,</p><p>Ya puede iniciar sesión.</p>");

        Assert.Contains("SIGRA", html);
        Assert.Contains("<h1", html);
        Assert.Contains("Su cuenta fue desbloqueada", html);
        Assert.Contains("Hola Ana,", html);
        Assert.Contains("mensaje automático", html);
    }

    [Fact]
    public void Un_parrafo_con_solo_un_enlace_se_convierte_en_boton_con_el_enlace_de_respaldo()
    {
        var html = PlantillaCorreo.Envolver("Recuperación", "<p>Hola,</p><p><a href=\"https://app.example.com/restablecer?t=abc\">Crear contraseña</a></p>");

        Assert.Contains("display:inline-block", html);
        Assert.Contains("Crear contraseña</a>", html);
        Assert.Contains("copie y pegue este enlace", html);
    }

    [Fact]
    public void Un_enlace_dentro_de_un_texto_conserva_su_color_sin_volverse_boton()
    {
        var html = PlantillaCorreo.Envolver("Aviso", "<p>Revise <a href=\"https://app.example.com\">el sistema</a> hoy.</p>");

        Assert.DoesNotContain("display:inline-block", html);
        Assert.Contains("color:#2F7D28;", html);
    }

    [Fact]
    public void Un_documento_html_completo_no_se_vuelve_a_envolver()
    {
        const string completo = "<html><body><p>Listo</p></body></html>";

        Assert.Equal(completo, PlantillaCorreo.Envolver("Asunto", completo));
    }

    [Fact]
    public void El_asunto_se_escapa_para_no_romper_el_html()
    {
        var html = PlantillaCorreo.Envolver("Datos <b>importantes</b>", "<p>Hola</p>");

        Assert.DoesNotContain("<b>importantes</b>", html);
        Assert.Contains("&lt;b&gt;importantes&lt;/b&gt;", html);
    }

    [Fact]
    public void El_texto_plano_conserva_los_enlaces_y_no_tiene_etiquetas()
    {
        var texto = PlantillaCorreo.TextoPlano("<p>Hola Ana,</p><p><a href=\"https://app.example.com/x\">Crear contraseña</a></p>");

        Assert.Contains("Hola Ana,", texto);
        Assert.Contains("https://app.example.com/x", texto);
        Assert.DoesNotContain("<", texto);
    }
}
