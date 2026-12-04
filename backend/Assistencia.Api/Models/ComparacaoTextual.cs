using System.Globalization;
using System.Text;

namespace Assistencia.Api.Models;

/// <summary>
/// Compara textos digitados por pessoas ignorando caixa, espaços nas bordas
/// e acentos (REG-LOC-001). A normalização vale apenas para comparar: o
/// valor original nunca é alterado (INV-LOC-001).
/// </summary>
public static class ComparacaoTextual
{
    public static string Normalizar(string? texto)
    {
        if (string.IsNullOrWhiteSpace(texto))
        {
            return string.Empty;
        }

        // FormD separa a letra base da marca de acento ("ó" -> "o" + U+0301).
        // A decomposição é feita pela plataforma e não depende de ICU.
        var decomposto = texto.Trim().Normalize(NormalizationForm.FormD);

        var normalizado = new StringBuilder(decomposto.Length);

        foreach (var caractere in decomposto)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(caractere)
                != UnicodeCategory.NonSpacingMark)
            {
                normalizado.Append(caractere);
            }
        }

        return normalizado.ToString().ToUpperInvariant();
    }

    public static bool SaoEquivalentes(string? primeiro, string? segundo)
    {
        var a = Normalizar(primeiro);
        var b = Normalizar(segundo);

        // REG-LOC-002: texto vazio não é equivalente a nada.
        return a.Length > 0 && string.Equals(a, b, StringComparison.Ordinal);
    }
}
