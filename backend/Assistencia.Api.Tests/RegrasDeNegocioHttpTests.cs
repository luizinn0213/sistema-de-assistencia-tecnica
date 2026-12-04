using System.Net;
using System.Net.Http.Json;
using Assistencia.Api.Enums;
using Assistencia.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace Assistencia.Api.Tests;

/// <summary>
/// Testes de integração: executam a operação pela API (pipeline completo),
/// aplicam a regra de negócio e verificam o estado persistido.
/// Rastreados em docs/av2/matriz-rastreabilidade.md (R1 e R3).
/// </summary>
public class RegrasDeNegocioHttpTests
{
    // R1 — Um técnico inativo não pode ficar disponível.
    [Fact]
    public async Task R1_TecnicoInativoNaoDeveFicarDisponivelPelaApi()
    {
        using var api = new ApiFactory();
        var tecnicoId = 0;

        api.ExecutarNoBanco(contexto =>
        {
            var tecnico = new Tecnico(
                1, "Marina Costa", "Manutenção", "Teresópolis", "RJ");
            tecnico.Inativar();
            contexto.Tecnicos.Add(tecnico);
            contexto.SaveChanges();
            tecnicoId = tecnico.Id;
        });

        var resposta = await api.CreateClient().PatchAsJsonAsync(
            $"/api/tecnicos/{tecnicoId}/disponibilidade",
            new { disponivel = true });

        Assert.Equal(HttpStatusCode.BadRequest, resposta.StatusCode);
        Assert.Equal(
            "Um técnico inativo não pode ficar disponível.",
            await resposta.Content.ReadAsStringAsync());

        api.ExecutarNoBanco(contexto =>
        {
            var salvo = contexto.Tecnicos.AsNoTracking().Single();
            Assert.False(salvo.Ativo);
            Assert.False(salvo.Disponivel);
        });
    }

    [Fact]
    public async Task R1_TecnicoAtivoPodeFicarDisponivelPelaApi()
    {
        using var api = new ApiFactory();
        var tecnicoId = 0;

        api.ExecutarNoBanco(contexto =>
        {
            var tecnico = new Tecnico(
                1, "Marina Costa", "Manutenção", "Teresópolis", "RJ");
            contexto.Tecnicos.Add(tecnico);
            contexto.SaveChanges();
            tecnicoId = tecnico.Id;
        });

        var resposta = await api.CreateClient().PatchAsJsonAsync(
            $"/api/tecnicos/{tecnicoId}/disponibilidade",
            new { disponivel = true });

        Assert.Equal(HttpStatusCode.OK, resposta.StatusCode);

        api.ExecutarNoBanco(contexto =>
            Assert.True(contexto.Tecnicos.AsNoTracking().Single().Disponivel));
    }

    // R3 — Uma seleção já respondida não pode receber uma segunda resposta.
    [Fact]
    public async Task R3_SelecaoJaAceitaNaoDeveReceberSegundaRespostaPelaApi()
    {
        using var api = new ApiFactory();
        var selecaoId = SemearSelecaoAguardandoResposta(api);
        var cliente = api.CreateClient();

        var primeira = await cliente.PostAsync(
            $"/api/matching/selecoes/{selecaoId}/aceitar", null);
        var segunda = await cliente.PostAsync(
            $"/api/matching/selecoes/{selecaoId}/aceitar", null);

        Assert.Equal(HttpStatusCode.OK, primeira.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, segunda.StatusCode);
        Assert.Equal(
            "Essa seleção já recebeu uma resposta.",
            await segunda.Content.ReadAsStringAsync());

        api.ExecutarNoBanco(contexto =>
        {
            var selecao = contexto.SelecoesTecnicos
                .Include(s => s.Historico)
                .AsNoTracking()
                .Single();

            // A segunda tentativa não alterou o estado nem o histórico:
            // "aguardando" + "aceita".
            Assert.Equal(StatusSelecaoTecnico.Aceita, selecao.Status);
            Assert.Equal(2, selecao.Historico.Count);
        });
    }

    [Fact]
    public async Task R3_SelecaoJaRecusadaNaoDeveSerAceitaPelaApi()
    {
        using var api = new ApiFactory();
        var selecaoId = SemearSelecaoAguardandoResposta(api);
        var cliente = api.CreateClient();

        var recusa = await cliente.PostAsJsonAsync(
            $"/api/matching/selecoes/{selecaoId}/recusar",
            new { motivo = "Agenda cheia." });
        var aceite = await cliente.PostAsync(
            $"/api/matching/selecoes/{selecaoId}/aceitar", null);

        Assert.Equal(HttpStatusCode.OK, recusa.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, aceite.StatusCode);

        api.ExecutarNoBanco(contexto =>
            Assert.Equal(
                StatusSelecaoTecnico.Recusada,
                contexto.SelecoesTecnicos.AsNoTracking().Single().Status));
    }

    private static int SemearSelecaoAguardandoResposta(ApiFactory api)
    {
        var selecaoId = 0;

        api.ExecutarNoBanco(contexto =>
        {
            var especialidade = new Especialidade("Notebooks", "Reparo");
            var tecnico = new Tecnico(
                1, "Marina Costa", "Manutenção", "Teresópolis", "RJ");
            tecnico.AlterarDisponibilidade(true);

            var equipamento = new Equipamento { Id = 1, ClienteId = 1 };
            var solicitacao = new Solicitacao(
                1, equipamento, especialidade, "Notebook não liga.");

            contexto.Solicitacoes.Add(solicitacao);
            contexto.Tecnicos.Add(tecnico);
            contexto.SaveChanges();

            var selecao = new SelecaoTecnico(
                solicitacao.Id, tecnico, especialidade);
            contexto.SelecoesTecnicos.Add(selecao);
            contexto.SaveChanges();

            selecaoId = selecao.Id;
        });

        return selecaoId;
    }
}
