namespace SIGRA.Abstracciones.Dtos;

public class SeccionReporteDto
{
    public string Titulo { get; set; } = "";
    public List<string> Columnas { get; set; } = new();
    public List<IReadOnlyList<string>> Filas { get; set; } = new();
    // La primera columna es la etiqueta y la segunda el valor de cada barra.
    public bool Grafico { get; set; }
}

public class ProgramacionReporteDto
{
    public int IdUsuario { get; set; }
    public string Formato { get; set; } = "pdf";
    public int DiaSemana { get; set; } = 1; // 1 = lunes ... 7 = domingo
    public string Correo { get; set; } = "";
    public DateTime? UltimoEnvio { get; set; }
}

public class ResultadoEnvioDto
{
    public bool Enviado { get; set; }
    public string Mensaje { get; set; } = "";
}
