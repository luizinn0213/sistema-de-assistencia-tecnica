# Tratamento de falhas e exceções

> Itens D01 a D04 da AV2 · Base teórica: Cap. 13 — *Nem todo problema é uma exceção* (p. 168), *Lançamento* e *Propagação* (p. 169), *Captura* (p. 170), *Validação não precisa de exceção* (p. 171), *Capturar onde existe tratamento* (p. 175), *Tratamento central na API* (p. 176), *Falha inesperada não deve vazar detalhes* (p. 179), *Exceções e estado* (p. 181), *Teste a exceção e o estado* e *Teste a fronteira* (p. 182).

## 1. Princípios adotados

1. **Violação de regra de negócio não é falha excepcional.** É um resultado previsto, com resposta estável (409) e mensagem de domínio.
2. **Falha excepcional é inesperada:** infraestrutura, banco ou defeito. Ela é registrada integralmente no servidor e o cliente recebe uma resposta genérica, sem detalhes internos.
3. **O domínio não conhece HTTP.** As entidades lançam `InvalidOperationException` ou `ArgumentException`; a tradução para status é feita na fronteira da API (Cap. 13, p. 175).
4. **Nenhuma captura genérica.** Não existe `catch (Exception)` sem filtro nem `catch` sem tipo no backend. A busca por `catch` sem tipo encontrou um caso, `AutenticacaoService.SenhaValida` (`catch { return false; }`), que ocultava qualquer falha. Ele foi restringido, no commit `df8650d`, aos tipos observados para hash malformado (`SaltParseException` e `ArgumentException`, esta última cobrindo `ArgumentOutOfRangeException`); qualquer outra falha agora propaga ao tratador global. Teste de não regressão: `AutenticacaoServiceTests.HashArmazenadoMalformadoDeveSerTratadoComoCredencialInvalida` (3 formas de hash).
5. **Registrar não é o mesmo que tratar** (p. 179): falhas esperadas são registradas como informação, sem pilha. Só a falha inesperada é registrada como erro, com a exceção completa.

---

## 2. D01 — As três situações de falha

| | **S1 — Violação de regra de negócio** | **S2 — Entrada inválida ou recurso inexistente** | **S3 — Falha excepcional inesperada** |
|---|---|---|---|
| **Natureza** | Esperada: o pedido é válido, mas o estado do domínio não permite | Esperada: o pedido referencia algo que não existe ou é inválido | **Inesperada:** o sistema não consegue cumprir o contrato |
| **Exemplo reproduzível** | `POST /api/avaliacoes` para uma execução **que já foi avaliada** | `GET /api/avaliacoes/999` (inexistente) e `GET /api/avaliacoes/0` (identificador inválido) | `GET /api/avaliacoes/1` com o banco indisponível (`no such table`) |
| **Quem detecta** | `AvaliacaoService.CriarAsync` | `AvaliacaoService.ObterPorIdAsync` | Entity Framework / provedor SQLite |
| **Exceção lançada** | `InvalidOperationException` | `KeyNotFoundException` (404) e `ArgumentException` (400) | `SqliteException` (não mapeada) |
| **Quem traduz** | `ApiExceptionFilter` | `ApiExceptionFilter` | `TratadorGlobalDeExcecoes` |
| **Status HTTP** | **409** Conflict | **404** Not Found / **400** Bad Request | **500** Internal Server Error |
| **Código estável** | `REGRA_DE_NEGOCIO_VIOLADA` | `RECURSO_NAO_ENCONTRADO` / `ENTRADA_INVALIDA` | `FALHA_INTERNA` |
| **Mensagem ao cliente** | A mensagem de domínio (`"Essa execução já possui uma avaliação."`) | A mensagem de domínio (`"Avaliação não encontrada."`) | **Genérica:** `"Não foi possível concluir a operação. Tente novamente e, se persistir, informe o código de rastreio."` |
| **Detalhes internos expostos** | Nenhum (mensagem de domínio é pública) | Nenhum | **Nenhum:** sem pilha, SQL, nome de tabela, caminho ou string de conexão |
| **Registro no servidor** | `Information`, sem pilha | `Information`, sem pilha | **`Error` com a exceção completa** e `traceId` |
| **Estado após a falha** | Inalterado (nenhuma segunda avaliação) | Inalterado | Nenhuma alteração persistida |

Corpo comum a todas as respostas de falha:

```json
{ "erro": "…", "codigo": "REGRA_DE_NEGOCIO_VIOLADA", "traceId": "0HN…" }
```

- `erro` é mantido porque o frontend já o consome (`services/*Api.ts`).
- `codigo` permite que clientes e testes reconheçam a falha sem depender do texto (p. 178).
- `traceId` correlaciona a resposta com a linha de log do servidor.

### Matriz HTTP do sistema (Cap. 13, p. 179)

| Situação | Status | Código |
|---|---|---|
| Operação concluída | 200 / 201 | — |
| Entrada inválida | 400 | `ENTRADA_INVALIDA` |
| Não autenticado / sem permissão | 401 | `NAO_AUTORIZADO` |
| Recurso inexistente | 404 | `RECURSO_NAO_ENCONTRADO` |
| Regra de negócio violada | 409 | `REGRA_DE_NEGOCIO_VIOLADA` |
| Falha inesperada | 500 | `FALHA_INTERNA` |

> Dados enviados no corpo da requisição, quando inválidos segundo as anotações do DTO (`[Range]`, `[StringLength]`), são recusados pelo ASP.NET (`[ApiController]`) com **400** antes de chegar ao serviço. Isso segue o Cap. 13, p. 171: "Validação não precisa de exceção".

---

## 3. D02 — Caminhos reproduzíveis de lançamento, propagação e tratamento

### Caminho de S1 — regra de negócio (lançamento → propagação → tradução)

```text
POST /api/avaliacoes { execucaoServicoId, clienteId, nota }
  → AvaliacoesController.Criar            (sem try/catch: propaga)
    → AvaliacaoService.CriarAsync
        ExisteParaExecucaoAsync == true
        throw new InvalidOperationException("Essa execução já possui uma avaliação.")   ← LANÇAMENTO
  ← a exceção sobe pelo controller                                                      ← PROPAGAÇÃO
  → ApiExceptionFilter.OnException        InvalidOperationException → 409             ← CAPTURA / TRADUÇÃO
  ← 409 { erro, codigo: REGRA_DE_NEGOCIO_VIOLADA, traceId }
```

Reprodução: `TratamentoExcecoesTests.S1_ExecucaoJaAvaliadaDeveRetornar409ComCodigoDaRegra`.

### Caminho de S3 — falha inesperada

```text
GET /api/avaliacoes/1   (banco sem esquema)
  → AvaliacoesController.ObterPorId
    → AvaliacaoService.ObterPorIdAsync
      → AvaliacaoRepository.ObterPorIdAsync
        EF Core executa SELECT … → SqliteException("no such table: …")                  ← LANÇAMENTO
  ← sobe pelo repositório, serviço e controller                                         ← PROPAGAÇÃO
  → ApiExceptionFilter.OnException        tipo não mapeado → NÃO trata (propaga)
  → UseExceptionHandler → TratadorGlobalDeExcecoes.TryHandleAsync                       ← CAPTURA
        LogError(exceção completa, método, caminho, traceId)
  ← 500 { erro: genérico, codigo: FALHA_INTERNA, traceId }
```

Reprodução: `TratamentoExcecoesTests.S3_FalhaDeInfraestruturaDeveRetornar500Generico`.

### Caminho já documentado do ciclo da solicitação

`Solicitacao.Cancelar()` lança `InvalidOperationException("Não é possível cancelar esta solicitação.")` em `EmExecucao`; o teste `SolicitacoesTests.NaoDeveCancelarPeloEndpointAposInicioDaExecucao` o verifica. Detalhes em [`ciclo-solicitacao.md`](ciclo-solicitacao.md).

### Onde a exceção é capturada (Cap. 13, p. 175)

| Camada | Responsabilidade diante da falha |
|---|---|
| Domínio (`Tecnico`, `Solicitacao`, `Avaliacao`…) | Detectar a transição ou valor inválido e lançar; **não** conhece HTTP |
| Aplicação (`AvaliacaoService`…) | Detectar recurso ausente e conflitos que dependem de consulta |
| Fronteira HTTP (`ApiExceptionFilter`, `TratadorGlobalDeExcecoes`) | Mapear falhas conhecidas para respostas estáveis e proteger as inesperadas |
| Frontend | Apresentar `erro`; não reimplementa a regra |

---

## 4. D03 — Falha excepcional tratada, sem ocultar e sem vazar

Implementação: `Filters/TratadorGlobalDeExcecoes.cs` (`IExceptionHandler`), registrado em `Program.cs` com `AddExceptionHandler` e `UseExceptionHandler` como **primeiro** middleware.

| Requisito do Cap. 13 | Como foi atendido | Evidência |
|---|---|---|
| Não ocultar a falha (p. 183) | A exceção completa vai para o log em nível `Error`, com método, caminho e `traceId`. Nada é engolido, nem convertido em sucesso ou `null`. | `S3_FalhaNaoDeveSerOcultada_DeveFicarNoLogComExcecaoETraceId` |
| Não expor informações internas (p. 179) | A resposta tem texto genérico, `codigo` e `traceId`. Pilha, SQL, nome de tabela, nome do banco e mensagem do provedor **não** aparecem. | `S3_RespostaNaoDeveVazarDetalhesInternos` |
| Correlação (p. 178–179) | O mesmo `traceId` está na resposta e na linha de log. | O mesmo teste compara `corpo.TraceId` com a mensagem de log |
| Não classificar tudo como o mesmo problema (p. 176, 183) | `ApiExceptionFilter` **só** traduz tipos conhecidos; o restante propaga para o tratador global. Não existe `catch (Exception)`. | `S1_*` e `S2_*` continuam 409/404/400 |
| Não tratar cancelamento como falha interna (p. 181) | `OperationCanceledException` não é tratada como 500 (o tratador retorna `false`). | Código do tratador |
| Registro proporcional (p. 179) | Falhas esperadas: `Information` sem pilha. Inesperadas: `Error` com pilha. Sem ruído de `LogError` para conflito de negócio. | `S1_RegraViolada_DeveSerRegistradaComoInformacaoSemPilha` |

### Antes × depois

| | Antes (`3e65604`) | Depois |
|---|---|---|
| Exceção não mapeada | `ApiExceptionFilter` devolvia `null` e não havia tratador próprio; a falha ficava com o comportamento padrão do framework (D03 da correção: "cai no comportamento padrão do ASP.NET, sem handler próprio nem teste") | `TratadorGlobalDeExcecoes`: registro interno + 500 genérico com `FALHA_INTERNA` |
| Corpo das falhas conhecidas | `{ erro }` | `{ erro, codigo, traceId }` (compatível com o frontend) |
| Teste da fronteira | Inexistente | `TratamentoExcecoesTests` (8 testes) |

### Estado após a falha (Cap. 13, p. 181)

- **S1:** `S1_RegraViolada_NaoDeveCriarSegundaAvaliacao` consulta o banco depois da requisição rejeitada e confirma uma única avaliação, a original.
- **Domínio:** as entidades validam **antes** de alterar (`Solicitacao.Cancelar`, `SelecaoTecnico.ValidarAguardandoResposta`, `Tecnico.AlterarDisponibilidade`), e por isso uma operação rejeitada não deixa o objeto inconsistente. Verificado pelos testes de domínio já existentes, por exemplo `CicloSolicitacaoTests.NaoDeveAlterarSolicitacaoEncerrada` e `MatchingTests.NaoDeveResponderSelecaoDuasVezes`.

### Limitações conhecidas

- Os controllers da AV1 (`TecnicosController`, `SolicitacoesController`, `MatchingController`, `EspecialidadesController`) possuem 17 blocos `catch` **específicos** (`InvalidOperationException`, `ArgumentException`) que traduzem localmente para `400` com texto simples. Eles convivem com o filtro central: os endpoints que propagam (por exemplo, `AvaliacoesController`) devolvem `409` com código estável. Migrar esses controllers para o filtro seria uma melhoria de consistência. **Não foi feita** para não ampliar o escopo e arriscar o contrato que o frontend já usa.
- `DbUpdateException` não é traduzida em uma falha de negócio específica; cai em S3. Traduzir exigiria confirmar o código de erro do provedor SQLite e um teste de integração do índice único (Cap. 13, p. 183), e fica como evolução.

---

## 5. D04 — Testes automatizados das três situações

Arquivo: `backend/Assistencia.Api.Tests/TratamentoExcecoesTests.cs`, apoiado por `ApiFactory.cs` (inicia a API **completa** com `WebApplicationFactory`, filtros e DI reais, sobre SQLite em memória exclusivo de cada teste).

| Teste | Situação | O que verifica |
|---|---|---|
| `S1_ExecucaoJaAvaliadaDeveRetornar409ComCodigoDaRegra` | S1 | Status 409, mensagem de domínio, `codigo` e `traceId` |
| `S1_RegraViolada_NaoDeveCriarSegundaAvaliacao` | S1 | **Estado:** continua existindo uma única avaliação, com a nota original |
| `S1_RegraViolada_DeveSerRegistradaComoInformacaoSemPilha` | S1 | Log em `Information`, sem exceção anexada e sem registros de nível `Error` |
| `S2_RecursoInexistenteDeveRetornar404` | S2 | 404, mensagem e `RECURSO_NAO_ENCONTRADO` |
| `S2_IdentificadorInvalidoDeveRetornar400` | S2 | 400, mensagem e `ENTRADA_INVALIDA` |
| `S3_FalhaDeInfraestruturaDeveRetornar500Generico` | S3 | 500, `FALHA_INTERNA`, mensagem genérica, `traceId` |
| `S3_RespostaNaoDeveVazarDetalhesInternos` | S3 | A resposta não contém `no such table`, nome de tabela, `Sqlite`, `SELECT`, pilha nem nome do banco |
| `S3_FalhaNaoDeveSerOcultada_DeveFicarNoLogComExcecaoETraceId` | S3 | Log `Error` com a exceção original (`no such table`) e o `traceId` da resposta |

A falha de S3 é **real**: o teste cria a aplicação sem esquema de banco, e o SQLite lança `SqliteException`. Nenhuma exceção é simulada com `throw` artificial.

### Os testes detectam o defeito? (mutação, Cap. 17)

Com o `UseExceptionHandler` **desligado temporariamente** (sem commitar), os testes de S3 falham e os de S1/S2 continuam passando:

```text
Failed S3_FalhaNaoDeveSerOcultada_DeveFicarNoLogComExcecaoETraceId
Failed S3_FalhaDeInfraestruturaDeveRetornar500Generico
Failed S3_RespostaNaoDeveVazarDetalhesInternos
Failed!  - Failed: 3, Passed: 5, Total: 8
```

Restaurado o código, os 8 passam; a suíte completa tem 178 testes aprovados (inclui o teste de `SenhaValida`).

### Como executar

```bash
dotnet test backend/Assistencia.Api.Tests/Assistencia.Api.Tests.csproj --filter "FullyQualifiedName~TratamentoExcecoesTests"
```
