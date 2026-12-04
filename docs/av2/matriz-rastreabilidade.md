# Matriz de rastreabilidade — fluxos × regras × implementação × testes

> Item F05 da AV2 · Base teórica: Cap. 14 — *O caminho entre requisito e comportamento* e *Rastreabilidade* (p. 188), *Evidência tem força diferente* (p. 189), *Estados mais úteis que porcentagens* (p. 190), *Uma matriz de rastreabilidade* e *Endereço de evidência* (p. 192–193).

Regra de preenchimento (Cap. 14, p. 192): **a tabela não é preenchida por aproximação.** "Teste existente" e "teste aprovado" são afirmações diferentes. Aqui, "executado" significa que o teste foi rodado no commit indicado na seção 6 e passou.

## 1. Estados usados (Cap. 14, p. 190)

| Estado | Significado |
|---|---|
| **Verificado** | Critério definido, implementação localizada, teste executado e aprovado, e comportamento observado conforme o esperado |
| **Parcial** | Parte do comportamento existe ou foi verificada, mas falta um elo |
| **Implementado sem verificação** | Há código correspondente, mas sem evidência automatizada suficiente |
| **Não localizado** | Nenhuma implementação correspondente |

## 2. Os três fluxos e as cinco regras

### Fluxos

| ID | Fluxo | Passos | Especificação |
|---|---|---|---|
| **FX-1** | Atendimento: abertura e seleção de técnico | Cliente abre solicitação → ranking de técnicos → seleção → aceite ou recusa | [`../proposta.md`](../proposta.md), [`../matriz-regras.md`](../matriz-regras.md) |
| **FX-2** | Ciclo de vida da solicitação | Estados `Aberta … Concluida`, histórico e cancelamento | [`ciclo-solicitacao.md`](ciclo-solicitacao.md) |
| **FX-3** | Diagnóstico → orçamento → execução → avaliação | Do aceite do técnico até a avaliação do cliente | [`diagnostico-orcamento/especificacao.md`](diagnostico-orcamento/especificacao.md), [`execucao-avaliacao/especificacao.md`](execucao-avaliacao/especificacao.md) |

### Regras

| ID | Regra de negócio | Objeto responsável | Fluxo |
|---|---|---|---|
| **R1** | Um técnico inativo não pode ficar disponível | `Tecnico` | FX-1 |
| **R2** | O equipamento da solicitação deve pertencer ao cliente | `Solicitacao` | FX-1 |
| **R3** | Uma seleção de técnico só recebe uma resposta (aceite ou recusa) | `SelecaoTecnico` | FX-1 |
| **R4** | A solicitação só avança para o estado seguinte e só pode ser cancelada antes de `EmExecucao` | `Solicitacao` | FX-2 |
| **R5** | Somente uma execução concluída pode ser avaliada, com nota de 1 a 5 e no máximo uma avaliação por execução | `Avaliacao` (+ `AvaliacaoService`) | FX-3 |

### Cobertura fluxo × regra

| | R1 | R2 | R3 | R4 | R5 |
|---|:-:|:-:|:-:|:-:|:-:|
| **FX-1** Atendimento e seleção | ● | ● | ● | | |
| **FX-2** Ciclo da solicitação | | | ● ¹ | ● | |
| **FX-3** Diagnóstico → avaliação | | | | ● ² | ● |

¹ O aceite da seleção também avança a solicitação para `EmDiagnostico` (`MatchingController.AceitarSelecao`).
² O avanço de estado da solicitação acompanha diagnóstico, orçamento e execução (`RegistrarEtapaDoAtendimento`).

---

## 3. Matriz principal: regra → implementação → testes → estado

Endereços de evidência no formato **arquivo › símbolo** (Cap. 14, p. 193). Todos os caminhos de teste estão em `backend/Assistencia.Api.Tests/` e os de código em `backend/Assistencia.Api/`.

### R1 — Técnico inativo não pode ficar disponível

| Elo | Evidência |
|---|---|
| Implementação | `Models/Tecnico.cs` › `AlterarDisponibilidade` (lança `InvalidOperationException`) e `Inativar` (zera a disponibilidade) |
| Endpoint | `Controllers/TecnicosController.cs` › `PATCH api/tecnicos/{id}/disponibilidade` |
| Ranking | `Repositories/MatchingRepository` filtra técnicos inativos e indisponíveis |
| Teste de domínio | `TecnicoTests` › `TecnicoInativo_NaoPodeFicarDisponivel`, `Inativar_DeveDeixarTecnicoIndisponivel` |
| Teste de ranking | `MatchingRankingTests` › `Ranking_NaoDeveMostrarTecnicoInativo`, `Ranking_NaoDeveMostrarTecnicoIndisponivel` |
| **Teste de API + persistência** | `RegrasDeNegocioHttpTests` › `R1_TecnicoInativoNaoDeveFicarDisponivelPelaApi` (400, mensagem e banco inalterado), `R1_TecnicoAtivoPodeFicarDisponivelPelaApi` |
| Sensibilidade (mutação) | Removida a condição em `AlterarDisponibilidade`: `TecnicoInativo_NaoPodeFicarDisponivel` e o teste de API **falham** |
| Frontend | `frontend/src/pages/PerfilTecnico.tsx` (botão de disponibilidade); apenas `lint` e `build` |
| **Estado** | **Verificado** (domínio, ranking, API e persistência). Frontend: implementado sem verificação de comportamento |

### R2 — Equipamento deve pertencer ao cliente

| Elo | Evidência |
|---|---|
| Implementação | `Models/Solicitacao.cs` › construtor (compara `equipamento.ClienteId` com `clienteId`) |
| Endpoint | `Controllers/SolicitacoesController.cs` › `POST api/solicitacoes/cliente/{clienteId}` |
| Teste de domínio | `SolicitacoesTests` › `SolicitacaoDeveIniciarComStatusAberta` (caminho válido) |
| **Teste de controller + banco real** | `SolicitacoesTests` › `NaoDeveAbrirComEquipamentoDeOutroCliente` (resultado 400 **e** `Assert.Empty(Solicitacoes)`); `DeveAbrirSolicitacaoValida` (registro persistido com os dados corretos) |
| Persistência | `Data/AppDbContext.cs` › `Solicitacao` → `Equipamento` com `DeleteBehavior.Restrict` |
| Frontend | `NovaSolicitacao.tsx`; apenas `lint` e `build` |
| **Estado** | **Verificado** na camada do controller com SQLite. **Lacuna:** não há teste HTTP pelo pipeline completo para esta regra (existe para R1, R3 e R5) |

### R3 — Seleção recebe uma única resposta

| Elo | Evidência |
|---|---|
| Implementação | `Models/SelecaoTecnico.cs` › `Aceitar`, `Recusar`, `ValidarAguardandoResposta` |
| Endpoint | `Controllers/MatchingController.cs` › `POST api/matching/selecoes/{id}/aceitar` e `/recusar` |
| Teste de domínio | `MatchingTests` › `NaoDeveResponderSelecaoDuasVezes`, `DeveAceitarSelecaoERegistrarHistorico`, `DeveRecusarSelecaoComMotivoERegistrarHistorico` |
| **Teste de API + persistência** | `RegrasDeNegocioHttpTests` › `R3_SelecaoJaAceitaNaoDeveReceberSegundaRespostaPelaApi` (200, depois 400; estado `Aceita` e histórico com 2 registros), `R3_SelecaoJaRecusadaNaoDeveSerAceitaPelaApi` |
| Sensibilidade (mutação) | Removida a validação: o teste de domínio e os dois de API **falham** |
| Frontend | `SolicitacoesTecnico.tsx`; apenas `lint` e `build` |
| **Estado** | **Verificado** (domínio, API e persistência) |

### R4 — Solicitação só avança um estado e só cancela antes da execução

| Elo | Evidência |
|---|---|
| Implementação | `Models/Solicitacao.cs` › `AlterarStatus`, `Cancelar`, `RegistrarAlteracaoStatus`; `Models/HistoricoSolicitacao.cs` |
| Endpoint | `Controllers/SolicitacoesController.cs` › `POST …/{id}/cancelar`, `GET …/{id}/historico` |
| Teste de domínio | `CicloSolicitacaoTests` › `NaoDevePularEtapas`, `NaoDeveVoltarParaStatusAnterior`, `NaoDeveAlterarParaOMesmoStatus`, `NaoDeveAlterarSolicitacaoEncerrada`, `DeveCancelarAntesDaExecucao`, `NaoDeveCancelarEmExecucao`, `NaoDeveCancelarSolicitacaoConcluida`, `CadaAlteracaoDeveGerarUmRegistroNoHistorico` |
| **Teste de controller + banco real** | `SolicitacoesTests` › `DeveCancelarPeloEndpointERegistrarHistorico` (status `Cancelada` salvo e 4 registros de histórico), `NaoDeveCancelarPeloEndpointAposInicioDaExecucao` (3 estados; **status e histórico inalterados**) |
| Persistência | `AppDbContext` › `HistoricoSolicitacao` com `Cascade`; migration `AddHistoricoSolicitacao` |
| Frontend | `MinhasSolicitacoes.tsx` (consulta de histórico e cancelamento); apenas `lint` e `build` |
| **Estado** | **Verificado** (domínio, controller e persistência). **Lacuna:** sem teste pelo pipeline HTTP completo |

### R5 — Avaliação: execução concluída, nota 1 a 5, uma por execução

| Elo | Evidência |
|---|---|
| Implementação | `Models/Avaliacao.cs` › construtor (status concluído e nota entre 1 e 5); `Services/AvaliacaoService.cs` › `CriarAsync` (uma por execução e somente o cliente da solicitação); `Dtos/CriarAvaliacaoDto.cs` (`[Range(1,5)]`) |
| Endpoint | `Controllers/AvaliacoesController.cs` › `POST api/avaliacoes` |
| Teste de domínio | `AvaliacaoTests` › `NaoDeveAvaliarExecucaoNaoConcluida`, `NaoDeveAceitarNotaForaDoIntervalo` (0 e 6), `DeveCriarAvaliacaoParaExecucaoConcluida` |
| **Teste de API + persistência** | `TratamentoExcecoesTests` › `S1_ExecucaoJaAvaliadaDeveRetornar409ComCodigoDaRegra` (409 com código estável) e `S1_RegraViolada_NaoDeveCriarSegundaAvaliacao` (banco mantém uma única avaliação, com a nota original) |
| Persistência | `AppDbContext` › índice único em `Avaliacao.ExecucaoServicoId` |
| Frontend | `ExecucaoAvaliacao.tsx`; apenas `lint` e `build` |
| **Estado** | **Verificado** (domínio, API e persistência) |

---

## 4. Rastreabilidade por fluxo (cadeia do Cap. 14, p. 188)

```text
FX-1  requisito (proposta.md: "cliente seleciona técnico; técnico aceita ou recusa")
        ↓ regras R1, R2, R3
        ↓ modelo: Tecnico, Solicitacao, SelecaoTecnico, ICriterioPontuacaoMatching (modelo-classes.md)
        ↓ código: TecnicosController, SolicitacoesController, MatchingController, MatchingService
        ↓ testes: TecnicoTests, SolicitacoesTests, MatchingTests, MatchingRankingTests,
                  MatchingLocalizacaoTests, RegrasDeNegocioHttpTests (R1, R3)
        ↓ comportamento: 400/200 pela API e banco conferido
```

```text
FX-2  requisito (ciclo-solicitacao.md: estados, histórico, cancelamento)
        ↓ regra R4
        ↓ modelo: Solicitacao, HistoricoSolicitacao
        ↓ código: SolicitacoesController (cancelar, historico)
        ↓ testes: CicloSolicitacaoTests, SolicitacoesTests
        ↓ comportamento: status e histórico persistidos; tentativa proibida não altera o banco
```

```text
FX-3  requisito (diagnostico-orcamento e execucao-avaliacao: 10 regras de execução e avaliação)
        ↓ regra R5 (e regras de execução listadas na seção 5)
        ↓ modelo: Diagnostico, Orcamento, ItemOrcamento, ExecucaoServico, Avaliacao
        ↓ código: Diagnosticos/Orcamentos/Execucoes/AvaliacoesController e services
        ↓ testes: DiagnosticoTests, OrcamentoTests, ExecucaoServicoTests, AvaliacaoTests,
                  TratamentoExcecoesTests (R5 pela API)
        ↓ comportamento: 409 e estado persistido conferidos para R5
```

---

## 5. Outras regras implementadas e verificadas (além das cinco principais)

| Regra | Implementação | Teste | Estado |
|---|---|---|---|
| Ranking soma especialidade (50), experiência e localização (30) | `Services/Matching/*` | `MatchingRankingTests` | Verificado |
| "Mesma cidade" ignora caixa, espaços e acentos (DEF-001) | `Tecnico.AtendeNaCidade`, `ComparacaoTextual` | `MatchingLocalizacaoTests`, `ComparacaoTextualTests`, `TecnicoTests` | Verificado (4 dos 11 testes de caracterização falhavam antes da correção) |
| Execução só nasce de orçamento aprovado | `ExecucaoServico` (construtor) | `ExecucaoServicoTests.NaoDeveCriarParaOrcamentoNaoAprovado` | Verificado no domínio; sem teste HTTP |
| Execução inicia e conclui em ordem | `ExecucaoServico.Iniciar/Concluir` | `ExecucaoServicoTests` | Verificado no domínio; sem teste HTTP |
| Orçamento só nasce de diagnóstico concluído | `Orcamento` (construtor) | `OrcamentoTests`, `OrcamentoServiceTests` | Verificado |
| Falhas conhecidas e inesperadas tratadas na fronteira | `ApiExceptionFilter`, `TratadorGlobalDeExcecoes` | `TratamentoExcecoesTests` (8) | Verificado ([`tratamento-excecoes.md`](tratamento-excecoes.md)) |
| Autenticação JWT e refresh token | `Security/*`, `AutenticacaoService` | `TokenServiceTests`, `AutenticacaoServiceTests`, `RefreshTokenTests` | Verificado no serviço; sem teste HTTP do `[Authorize]` |

---

## 6. Execução que sustenta os estados acima

Executado em **Linux, .NET SDK 10.0.115**, na branch `claude/laughing-hopper-850u2v`:

```bash
dotnet test backend/Assistencia.Api.Tests/Assistencia.Api.Tests.csproj
# Passed!  - Failed: 0, Passed: 182, Skipped: 0, Total: 182
```

Frontend: `npm ci`, `npm run lint` e `npm run build` terminaram com código 0. Esses comandos **não** verificam o comportamento das telas.

O que a matriz **não** afirma: nenhuma tela foi exercitada por teste automatizado; as telas aparecem na coluna "Frontend" como implementadas, com verificação limitada à compilação e ao lint.

---

## 7. Lacunas registradas

1. **Frontend sem teste de comportamento:** nenhum framework de teste de interface está configurado.
2. **R2 e R4 sem teste pelo pipeline HTTP completo:** são verificadas no controller com banco SQLite real, que já confere o estado persistido.
3. **Regras de execução e orçamento** têm teste de domínio, mas não de API.
4. **`[Authorize]`:** o serviço de autenticação é testado, mas não há teste HTTP que comprove a recusa de requisição sem token em `AtendimentosController`.
5. **Concorrência:** não há teste de duas respostas simultâneas à mesma seleção. R3 é protegida pela verificação de estado no objeto, que vale para chamadas sequenciais; nenhuma restrição do banco foi criada para ela.

A auditoria final ([`auditoria-final.md`](auditoria-final.md)) consolida estas lacunas contra os 40 itens da rubrica.
