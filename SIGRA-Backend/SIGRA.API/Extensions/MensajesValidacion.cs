using System.Text.RegularExpressions;
using Microsoft.AspNetCore.Mvc.ModelBinding;

namespace SIGRA.API.Extensions;

/// <summary>
/// Traduce los errores de lectura de datos (campos vacíos o con formato incorrecto) a mensajes en español que dicen
/// qué campo revisar y cómo corregirlo, sin nombres técnicos como "$.fechaInicio".
/// </summary>
public static partial class MensajesValidacion
{
    public static string[] Listar(ModelStateDictionary estado) =>
        estado.Where(x => x.Value?.Errors.Count > 0)
              .Select(x => Mensaje(x.Key, x.Value!.Errors[0]))
              .Distinct()
              .ToArray();

    private static string Mensaje(string llave, ModelError error)
    {
        var campo = NombreCampo(llave);
        var texto = $"{error.ErrorMessage} {error.Exception?.Message}";
        if (texto.Contains("required", StringComparison.OrdinalIgnoreCase))
            return campo is null ? "Faltan datos obligatorios. Complete el formulario e inténtelo de nuevo." : $"El campo «{campo}» es obligatorio. Complételo e inténtelo de nuevo.";
        if (campo is null)
            return "Los datos enviados no tienen el formato esperado. Revise el formulario e inténtelo de nuevo.";
        var pista = Pista(campo);
        return $"El campo «{campo}» no tiene un valor válido. {pista}";
    }

    private static string Pista(string campo) => campo switch
    {
        _ when campo.StartsWith("fecha", StringComparison.OrdinalIgnoreCase) => "Seleccione una fecha válida en el calendario.",
        _ when campo.Contains("monto", StringComparison.OrdinalIgnoreCase) || campo.Contains("precio", StringComparison.OrdinalIgnoreCase)
            || campo.Contains("cantidad", StringComparison.OrdinalIgnoreCase) => "Escriba solo números, sin letras ni símbolos.",
        _ => "Revise que esté completo y con el formato correcto."
    };

    private static string? NombreCampo(string llave)
    {
        var ultimo = llave.Replace("$.", string.Empty).Replace("$", string.Empty).Split('.').LastOrDefault(p => p.Length > 0);
        if (string.IsNullOrWhiteSpace(ultimo) || ultimo.Equals("dto", StringComparison.OrdinalIgnoreCase)) return null;
        ultimo = Indice().Replace(ultimo, string.Empty);
        if (ultimo.StartsWith("id", StringComparison.OrdinalIgnoreCase) && ultimo.Length > 2 && char.IsUpper(ultimo[2])) ultimo = ultimo[2..];
        var palabras = Mayusculas().Replace(ultimo, " $1").Trim().ToLowerInvariant();
        return palabras.Length == 0 ? null : char.ToUpperInvariant(palabras[0]) + palabras[1..];
    }

    [GeneratedRegex(@"\[\d+\]")] private static partial Regex Indice();
    [GeneratedRegex(@"(?<!^)([A-Z])")] private static partial Regex Mayusculas();
}
