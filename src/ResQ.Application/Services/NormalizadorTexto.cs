using System.Globalization;
using System.Text;

namespace ResQ.Application.Services;

/// <summary>
/// Para comparar y buscar texto escrito a mano: sin distinguir mayusculas,
/// tildes (ni la ñ) ni espacios de mas. "Sofía  GÓMEZ" y "sofia gomez" dan lo mismo.
/// </summary>
public static class NormalizadorTexto
{
    public static string Normalizar(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto)) return string.Empty;

        var descompuesto = texto.Trim().ToLowerInvariant().Normalize(NormalizationForm.FormD);
        var sinTildes = new string(descompuesto
            .Where(c => CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark)
            .ToArray());

        return string.Join(" ", sinTildes.Split(new[] { ' ', '\n', '\r', '\t' }, StringSplitOptions.RemoveEmptyEntries));
    }

    /// <summary>El texto contiene lo buscado, sin distinguir mayusculas ni tildes.</summary>
    public static bool Contiene(string? texto, string? buscado)
    {
        var aBuscar = Normalizar(buscado);
        return aBuscar.Length > 0 && Normalizar(texto).Contains(aBuscar, StringComparison.Ordinal);
    }
}
