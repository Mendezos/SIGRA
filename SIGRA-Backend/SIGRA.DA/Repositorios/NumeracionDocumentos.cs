using System.Data;
using Dapper;

namespace SIGRA.DA.Repositorios;

// Un solo formato para facturas y notas de crédito: PREFIJO-AAAA-0001, consecutivo por año.
internal static class NumeracionDocumentos
{
    // tabla y columna son nombres fijos del código, nunca datos del usuario.
    public static async Task<string> SiguienteAsync(IDbConnection conexion, IDbTransaction transaccion, string tabla, string columna, string prefijo, int anio)
    {
        var inicio = $"{prefijo}-{anio}-";
        var ultimo = await conexion.ExecuteScalarAsync<int?>(
            $"SELECT MAX(TRY_CONVERT(INT, SUBSTRING({columna}, @desde, 10))) FROM {tabla} WITH (UPDLOCK, HOLDLOCK) WHERE {columna} LIKE @patron",
            new { desde = inicio.Length + 1, patron = inicio + "%" }, transaccion);
        return $"{inicio}{(ultimo ?? 0) + 1:0000}";
    }
}
