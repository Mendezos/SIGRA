namespace SIGRA.Abstracciones.Dtos;

public class TipoInformeDto
{
    public string Clave { get; set; } = "";
    public string Nombre { get; set; } = "";
    public bool RequierePeriodo { get; set; }
    public bool RequiereSerie { get; set; }
}

public class SolicitudInformeDto
{
    public string Clave { get; set; } = "";
    public DateOnly? Desde { get; set; }
    public DateOnly? Hasta { get; set; }
    public string? NumeroSerie { get; set; }
    // Solo lo usa el listado de baterías próximas a vencer.
    public string? Cliente { get; set; }
    public string Formato { get; set; } = "pdf";
}

public class InformeGeneradoDto
{
    public int IdInforme { get; set; }
    public string Titulo { get; set; } = "";
    public string Periodo { get; set; } = "";
    public string Formato { get; set; } = "";
    public DateTime Fecha { get; set; }
}

public class TablaInformeDto
{
    public string Titulo { get; set; } = "";
    public string Periodo { get; set; } = "";
    public List<string> Columnas { get; set; } = new();
    public List<IReadOnlyList<string>> Filas { get; set; } = new();
}
