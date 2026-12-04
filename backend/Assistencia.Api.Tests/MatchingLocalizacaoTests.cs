using Assistencia.Api.Data;
using Assistencia.Api.Enums;
using Assistencia.Api.Models;
using Assistencia.Api.Repositories;
using Assistencia.Api.Services.Contracts;
using Assistencia.Api.Services.Matching;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

namespace Assistencia.Api.Tests;

/// <summary>
/// Testes de caracterização do defeito DEF-001 (docs/av2/registro-depuracao.md):
/// a cidade informada pelo cliente sem acento não era reconhecida como a
/// mesma cidade do técnico, e o técnico perdia os 30 pontos de localização.
/// </summary>
public class MatchingLocalizacaoTests : IDisposable
{
    private const string CidadeDoTecnico = "Teresópolis";

    private readonly SqliteConnection _conexao;
    private readonly AppDbContext _context;

    public MatchingLocalizacaoTests()
    {
        _conexao = new SqliteConnection(
            "DataSource=:memory:;Foreign Keys=False");
        _conexao.Open();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite(_conexao)
            .Options;

        _context = new AppDbContext(options);
        _context.Database.EnsureCreated();
    }

    public void Dispose()
    {
        _context.Dispose();
        _conexao.Dispose();
    }

    [Theory]
    [InlineData("Teresópolis")]            // idêntica (linha de base)
    [InlineData("teresópolis")]            // caixa diferente
    [InlineData("  Teresópolis  ")]        // espaços nas bordas
    [InlineData("Teresopolis")]            // sem acento (DEF-001)
    [InlineData("TERESOPOLIS")]            // sem acento e em caixa alta
    [InlineData("Tereso\u0301polis")]      // acento decomposto (NFD)
    public async Task MesmaCidadeDeveIgnorarCaixaEspacosEAcentos(
        string cidadeInformada)
    {
        var especialidade = await CriarEspecialidadeAsync();
        await CriarTecnicoAsync(CidadeDoTecnico, especialidade);

        var ranking = await CriarServico().GerarRankingAsync(
            especialidade.Id,
            cidadeInformada);

        var tecnico = Assert.Single(ranking);
        Assert.True(tecnico.MesmaCidade);
        Assert.Contains(
            "Atende na mesma cidade",
            tecnico.Destaques);
    }

    [Theory]
    [InlineData("Petrópolis")]
    [InlineData("Teresopolis do Sul")]
    [InlineData("")]
    [InlineData(null)]
    public async Task CidadeDiferenteOuVaziaNaoDeveContarComoMesmaCidade(
        string? cidadeInformada)
    {
        var especialidade = await CriarEspecialidadeAsync();
        await CriarTecnicoAsync(CidadeDoTecnico, especialidade);

        var ranking = await CriarServico().GerarRankingAsync(
            especialidade.Id,
            cidadeInformada);

        var tecnico = Assert.Single(ranking);
        Assert.False(tecnico.MesmaCidade);
        Assert.DoesNotContain(
            "Atende na mesma cidade",
            tecnico.Destaques);
    }

    [Fact]
    public async Task TecnicoDaMesmaCidadeSemAcentoDeveFicarNaFrenteNoRanking()
    {
        var especialidade = await CriarEspecialidadeAsync();

        // Mesmo nível e anos: a única diferença é a localização.
        await CriarTecnicoAsync("Petrópolis", especialidade, "Ana");
        await CriarTecnicoAsync(CidadeDoTecnico, especialidade, "Zeca");

        var ranking = await CriarServico().GerarRankingAsync(
            especialidade.Id,
            "teresopolis");

        Assert.Equal("Zeca", ranking[0].NomeExibicao);
        Assert.Equal(30, ranking[0].Pontuacao - ranking[1].Pontuacao);
    }

    private async Task<Especialidade> CriarEspecialidadeAsync()
    {
        var especialidade = new Especialidade("Redes", "Atendimento de Redes");
        _context.Especialidades.Add(especialidade);
        await _context.SaveChangesAsync();
        return especialidade;
    }

    private async Task CriarTecnicoAsync(
        string cidade,
        Especialidade especialidade,
        string nome = "Marina Costa")
    {
        var tecnico = new Tecnico(
            _context.Tecnicos.Count() + 1,
            nome,
            "Técnico de testes",
            cidade,
            "RJ");
        tecnico.AdicionarEspecialidade(
            especialidade,
            NivelExperiencia.Intermediario,
            3);
        tecnico.AlterarDisponibilidade(true);

        _context.Tecnicos.Add(tecnico);
        await _context.SaveChangesAsync();
    }

    private IMatchingService CriarServico()
    {
        var criterios = new ICriterioPontuacaoMatching[]
        {
            new CriterioEspecialidade(),
            new CriterioExperiencia(),
            new CriterioLocalizacao()
        };

        return new MatchingService(
            new MatchingRepository(_context),
            criterios);
    }
}
