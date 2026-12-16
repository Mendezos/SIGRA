using NSubstitute;
using SIGRA.Abstracciones.Interfaces.InterfacesDA;

namespace SIGRA.Pruebas;

/// <summary>Catálogos CRM simulados: el código propio de cada registro sigue el formato de su tabla.</summary>
internal static class CatalogosDePrueba
{
    private static readonly Dictionary<string, string> Prefijos = new()
    {
        ["Cliente"] = "CL", ["Prospecto"] = "PR", ["ContactoEmpresa"] = "CN", ["Cotizacion"] = "COT",
        ["SeguimientoCRM"] = "SG", ["SerieContactoCRM"] = "SC", ["RecordatorioBateria"] = "BT",
        ["InteraccionCRM"] = "IN", ["NotaCRM"] = "NT", ["PlantillaContrato"] = "PL"
    };

    public static ICrmCatalogosDA Crear()
    {
        var catalogos = Substitute.For<ICrmCatalogosDA>();
        catalogos.CodigoAsync(default!, default).ReturnsForAnyArgs(ci =>
            Task.FromResult($"{Prefijos[ci.ArgAt<string>(0)]}-{ci.ArgAt<int>(1):0000}"));
        return catalogos;
    }
}
