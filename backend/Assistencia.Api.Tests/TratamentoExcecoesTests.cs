using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using Assistencia.Api.Enums;
using Assistencia.Api.Filters;
using Assistencia.Api.Models;
using Microsoft.Extensions.Logging;

namespace Assistencia.Api.Tests;

/// <summary>
/// Testes das TRÊS situações de falha de docs/av2/tratamento-excecoes.md,
/// verificados na fronteira HTTP (Cap. 13 — "Teste a fronteira", p. 182):
///   S1  violação de regra de negócio  -> 409 REGRA_DE_NEGOCIO_VIOLADA
///   S2  entrada inválida / inexistente -> 400 / 404
///   S3  falha excepcional inesperada   -> 500 FALHA_INTERNA, sem vazamento
/// </summary>
public class TratamentoExcecoesTests
{
    private static readonly JsonSerializerOptions Json =
        new() { PropertyNameCaseInsensitive = true };

    // ---------- S1: violação de regra de negócio ----------

    [Fact]
    public async Task S1_ExecucaoJaAvaliadaDeveRetornar409ComCodigoDaRegra()
    {
        using var api = new ApiFactory();
        var execucaoId = SemearExecucaoJaAvaliada(api);

        var cliente = api.CreateClient();
        var resposta = await cliente.PostAsJsonAsync(
            "/api/avaliacoes",
            new { execucaoServicoId = execucaoId, clienteId = 1, nota = 4 });

        Assert.Equal(HttpStatusCode.Conflict, resposta.StatusCode);

        var corpo = await Ler(resposta);
        Assert.Equal(
            "Essa execução já possui uma avaliação.",
            corpo.Erro);
        Assert.Equal(RespostaDeErro.RegraDeNegocioViolada, corpo.Codigo);
        Assert.False(string.IsNullOrWhiteSpace(corpo.TraceId));
    }

    [Fact]
    public async Task S1_RegraViolada_NaoDeveCriarSegundaAvaliacao()
    {
        using var api = new ApiFactory();
        var execucaoId = SemearExecucaoJaAvaliada(api);

        await api.CreateClient().PostAsJsonAsync(
            "/api/avaliacoes",
            new { execucaoServicoId = execucaoId, clienteId = 1, nota = 1 });

        api.ExecutarNoBanco(contexto =>
        {
            var avaliacoes = contexto.Avaliacoes.ToList();

            // O estado persistido permanece com a avaliação original.
            var unica = Assert.Single(avaliacoes);
            Assert.Equal(5, unica.Nota);
        });
    }

    [Fact]
    public async Task S1_RegraViolada_DeveSerRegistradaComoInformacaoSemPilha()
    {
        using var api = new ApiFactory();
        var execucaoId = SemearExecucaoJaAvaliada(api);

        await api.CreateClient().PostAsJsonAsync(
            "/api/avaliacoes",
            new { execucaoServicoId = execucaoId, clienteId = 1, nota = 4 });

        var registro = Assert.Single(
            api.Logs.Registros,
            r => r.Categoria.EndsWith(nameof(ApiExceptionFilter)));

        Assert.Equal(LogLevel.Information, registro.Nivel);
        Assert.Null(registro.Excecao);
        Assert.DoesNotContain(
            api.Logs.Registros,
            r => r.Nivel >= LogLevel.Error);
    }

    // ---------- S2: entrada inválida e recurso inexistente ----------

    [Fact]
    public async Task S2_RecursoInexistenteDeveRetornar404()
    {
        using var api = new ApiFactory();

        var resposta = await api.CreateClient()
            .GetAsync("/api/avaliacoes/999");

        Assert.Equal(HttpStatusCode.NotFound, resposta.StatusCode);

        var corpo = await Ler(resposta);
        Assert.Equal("Avaliação não encontrada.", corpo.Erro);
        Assert.Equal(RespostaDeErro.RecursoNaoEncontrado, corpo.Codigo);
    }

    [Fact]
    public async Task S2_IdentificadorInvalidoDeveRetornar400()
    {
        using var api = new ApiFactory();

        var resposta = await api.CreateClient()
            .GetAsync("/api/avaliacoes/0");

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);

        var corpo = await Ler(resposta);
        Assert.Equal("A avaliação é obrigatória.", corpo.Erro);
        Assert.Equal(RespostaDeErro.EntradaInvalida, corpo.Codigo);
    }

    // ---------- S3: falha excepcional inesperada ----------

    [Fact]
    public async Task S3_FalhaDeInfraestruturaDeveRetornar500Generico()
    {
        // Banco SEM esquema: a consulta lança SqliteException
        // ("no such table"), uma falha real e não mapeada.
        using var api = new ApiFactory(criarEsquema: false);

        var resposta = await api.CreateClient()
            .GetAsync("/api/avaliacoes/1");

        Assert.Equal(
            HttpStatusCode.InternalServerError,
            resposta.StatusCode);

        var corpo = await Ler(resposta);
        Assert.Equal(RespostaDeErro.FalhaInterna, corpo.Codigo);
        Assert.Equal(RespostaDeErro.MensagemFalhaInterna, corpo.Erro);
        Assert.False(string.IsNullOrWhiteSpace(corpo.TraceId));
    }

    [Fact]
    public async Task S3_RespostaNaoDeveVazarDetalhesInternos()
    {
        using var api = new ApiFactory(criarEsquema: false);

        var resposta = await api.CreateClient()
            .GetAsync("/api/avaliacoes/1");

        var texto = await resposta.Content.ReadAsStringAsync();

        Assert.DoesNotContain("no such table", texto, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("Avaliacoes", texto);
        Assert.DoesNotContain("Sqlite", texto, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("SELECT", texto, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("   at ", texto); // pilha de chamadas
        Assert.DoesNotContain("api_", texto);   // nome do banco
    }

    [Fact]
    public async Task S3_FalhaNaoDeveSerOcultada_DeveFicarNoLogComExcecaoETraceId()
    {
        using var api = new ApiFactory(criarEsquema: false);

        var resposta = await api.CreateClient()
            .GetAsync("/api/avaliacoes/1");
        var corpo = await Ler(resposta);

        var registro = Assert.Single(
            api.Logs.Registros,
            r => r.Categoria.EndsWith(nameof(TratadorGlobalDeExcecoes)));

        Assert.Equal(LogLevel.Error, registro.Nivel);
        Assert.NotNull(registro.Excecao);
        Assert.Contains(
            "no such table",
            registro.Excecao!.ToString(),
            StringComparison.OrdinalIgnoreCase);
        Assert.Contains(corpo.TraceId!, registro.Mensagem);
    }

    // ---------- apoio ----------

    private static async Task<CorpoDeErro> Ler(HttpResponseMessage resposta)
    {
        var corpo = await resposta.Content
            .ReadFromJsonAsync<CorpoDeErro>(Json);

        return Assert.IsType<CorpoDeErro>(corpo);
    }

    private sealed record CorpoDeErro(
        string? Erro,
        string? Codigo,
        string? TraceId);

    /// <summary>
    /// Persiste uma execução concluída que já possui avaliação do cliente 1.
    /// </summary>
    private static int SemearExecucaoJaAvaliada(ApiFactory api)
    {
        var execucaoId = 0;

        api.ExecutarNoBanco(contexto =>
        {
            var tecnico = new Tecnico(
                1, "Técnico Teste", "Manutenção", "Teresópolis", "RJ");
            tecnico.AlterarDisponibilidade(true);

            var especialidade = new Especialidade("Notebooks", "Reparo");

            var selecao = new SelecaoTecnico(1, tecnico, especialidade);
            selecao.Aceitar();

            var diagnostico = new Diagnostico(selecao, "Placa danificada.");
            diagnostico.AlterarInformacoes(
                "Placa danificada.", "Substituir o componente.");
            diagnostico.Concluir();

            var orcamento = new Orcamento(diagnostico);
            orcamento.AdicionarItem(
                "Componente", TipoItemOrcamento.Peca, 1, 150m);
            orcamento.Enviar();
            orcamento.Aprovar();

            var execucao = new ExecucaoServico(orcamento);
            execucao.Iniciar();
            execucao.Concluir();

            contexto.ExecucoesServicos.Add(execucao);
            contexto.Avaliacoes.Add(new Avaliacao(execucao, 1, 5));
            contexto.SaveChanges();

            execucaoId = execucao.Id;
        });

        return execucaoId;
    }
}
