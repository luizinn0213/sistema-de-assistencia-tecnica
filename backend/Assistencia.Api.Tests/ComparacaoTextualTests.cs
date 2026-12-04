using Assistencia.Api.Models;

namespace Assistencia.Api.Tests;

public class ComparacaoTextualTests
{
    [Theory]
    [InlineData("Teresópolis", "Teresópolis", true)]
    [InlineData("Teresópolis", "teresópolis", true)]
    [InlineData("Teresópolis", "  Teresópolis  ", true)]
    [InlineData("Teresópolis", "Teresopolis", true)]
    [InlineData("Teresópolis", "TERESOPOLIS", true)]
    [InlineData("Teresópolis", "Teresópolis", true)]
    [InlineData("São Paulo", "sao paulo", true)]
    [InlineData("Teresópolis", "Petrópolis", false)]
    [InlineData("Teresópolis", "Teresopolis do Sul", false)]
    [InlineData("Teresópolis", "", false)]
    [InlineData("Teresópolis", "   ", false)]
    [InlineData("Teresópolis", null, false)]
    [InlineData(null, "Teresópolis", false)]
    [InlineData("", "", false)]
    public void DeveCompararIgnorandoCaixaEspacosEAcentos(
        string? primeiro,
        string? segundo,
        bool esperado)
    {
        Assert.Equal(
            esperado,
            ComparacaoTextual.SaoEquivalentes(primeiro, segundo));
    }

    [Fact]
    public void NormalizarNaoDeveAlterarOTextoOriginal()
    {
        var original = "  Teresópolis ";

        var normalizado = ComparacaoTextual.Normalizar(original);

        Assert.Equal("TERESOPOLIS", normalizado);
        Assert.Equal("  Teresópolis ", original);
    }
}
