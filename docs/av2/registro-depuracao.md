# Registro de depuração — DEF-001: técnico perde pontos de localização quando a cidade vem sem acento

> Itens E01 a E06 da AV2 · Base teórica: Cap. 15 — *Esperado e observado* e *Reprodução* (p. 205), *Linha de base* e *Hipóteses* (p. 206), *Evidência* e *Redução do espaço de busca* (p. 207), *Logs* e *Testes como ferramenta de investigação* (p. 210), *A menor correção coerente* (p. 212), *Verificação após a correção* e *Não regressão* (p. 213), *Causa raiz* e *Não confunda causa com localização* (p. 215–216); Cap. 16 — *Critérios para comparar técnicas* (p. 222).

## 0. Natureza do defeito

O defeito **existia no código entregue na AV2 inicial** (commit `3e65604`). Ele **não foi introduzido de forma proposital**: foi encontrado ao ler `MatchingService` para a revisão da regra "mesma cidade". Nenhum teste existente o cobria, porque todos os testes de localização usam a mesma grafia em ambos os lados (`"Teresópolis"` e `"Teresópolis"`).

| Campo | Valor |
|---|---|
| ID | DEF-001 |
| Área | Matching de técnicos (`MatchingService`) |
| Gravidade | Média: ranking incorreto, sem perda de dados |

---

## 1. Linha de base (Cap. 15, p. 206)

Registrada **antes de qualquer alteração de código**:

```text
$ git status --short
(vazio)

$ git branch --show-current
claude/laughing-hopper-850u2v

$ git rev-parse HEAD
3e656040e1fed19ae16f8a7a6b00d9244306a2f2
```

Ambiente: .NET SDK 10.0.115, Linux, SQLite em memória, `InvariantGlobalization=False`.

---

## 2. E01 e E02 — Defeito reproduzível, comportamento esperado e observado

### Reprodução (Cap. 15, p. 205)

| Item | Registro |
|---|---|
| Estado inicial | Um técnico ativo e disponível, cidade de atendimento `Teresópolis`, especialidade `Redes`, nível Intermediário, 3 anos |
| Dados envolvidos | Cidade informada pelo cliente: `Teresopolis` (sem acento) |
| Sequência de ações | `MatchingService.GerarRankingAsync(especialidadeId, "Teresopolis")`; o mesmo caminho é usado por `GET` do ranking no `MatchingController` |
| Ambiente | Teste automatizado com SQLite em memória |
| Frequência | Determinística: ocorre em todas as execuções |

### Esperado × observado

```text
Esperado:
- o técnico de Teresópolis é reconhecido como "mesma cidade";
- MesmaCidade = true;
- Destaques contém "Atende na mesma cidade";
- a pontuação inclui 30 pontos de localização.

Observado (commit 3e65604 + teste de caracterização):
- MesmaCidade = false;
- Destaques não contém "Atende na mesma cidade";
- a pontuação não inclui os 30 pontos;
- um técnico de outra cidade com mesmo nível e anos fica à frente no ranking.
```

### Evidência da reprodução

O teste de caracterização foi escrito **antes** da correção e commitado falhando (commit `cdf1ce0`). Para reproduzir:

```bash
git checkout cdf1ce0
dotnet test backend/Assistencia.Api.Tests --filter "FullyQualifiedName~MatchingLocalizacaoTests"
```

Saída observada (executada em um checkout limpo desse commit):

```text
Failed MatchingLocalizacaoTests.MesmaCidadeDeveIgnorarCaixaEspacosEAcentos(cidadeInformada: "Teresopolis")
Failed MatchingLocalizacaoTests.MesmaCidadeDeveIgnorarCaixaEspacosEAcentos(cidadeInformada: "Teresópolis")   <- forma decomposta (o + U+0301)
Failed MatchingLocalizacaoTests.MesmaCidadeDeveIgnorarCaixaEspacosEAcentos(cidadeInformada: "TERESOPOLIS")
Failed MatchingLocalizacaoTests.TecnicoDaMesmaCidadeSemAcentoDeveFicarNaFrenteNoRanking
Failed!  - Failed: 4, Passed: 7, Skipped: 0, Total: 11
```

O que **passou** também é informação: grafia idêntica, caixa diferente, espaços nas bordas, cidade realmente diferente, cidade vazia e cidade nula.

---

## 3. E03 — Hipóteses e investigação com evidências

Cada hipótese foi formulada de modo que uma observação pudesse enfraquecê-la (Cap. 15, p. 206).

| Hipótese | Se for verdadeira, deve-se observar | Evidência | Estado |
|---|---|---|---|
| **H1** — Espaços nas bordas impedem a igualdade | `"  Teresópolis  "` falha | **Passou** (teste `"  Teresópolis  "`); o código já aplica `Trim()` | **Descartada** |
| **H2** — A diferença de caixa impede a igualdade | `"teresópolis"` falha | **Passou**; `OrdinalIgnoreCase` ignora a caixa | **Descartada** |
| **H3** — O acento é tratado como letra diferente | `"Teresopolis"` e `"TERESOPOLIS"` falham; os pontos de código diferem em `ó` | **Falharam**; a probe mostra `U+00F3` × `U+006F` | **Confirmada** |
| **H4** — A forma Unicode decomposta (`o` + `U+0301`) não é reconhecida | `"Teresópolis"` falha | **Falhou**; a probe mostra `len=12` e `IsNormalized(FormC)=False` | **Confirmada** (mesmo mecanismo de H3) |
| **H5** — `CriterioLocalizacao` calcula errado | Teste com `MesmaCidade = true` falha | `CriterioLocalizacao_DeveAdicionar30PontosNaMesmaCidade` **passa**; e o ranking já chega a ele com `MesmaCidade = false` | **Descartada**: o critério é correto, a entrada é que está errada |

### Probe de observação

Para H3 e H4 foi usada uma probe temporária (não commitada) que imprime, no ponto da comparação, os valores que um depurador mostraria em uma janela de observação (Cap. 15, *Inspeção de variáveis*, p. 208). Ela comparou os pontos de código de cada par e o resultado de duas formas de comparar:

```csharp
var ordinalIgnoreCase = string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
var cmpInvariante = CultureInfo.InvariantCulture.CompareInfo
    .Compare(a, b, CompareOptions.IgnoreCase | CompareOptions.IgnoreNonSpace) == 0;
```

Saída observada (trecho):

```text
InvariantGlobalization=False
informada="Teresópolis" len=11 IsNormalized(FormC)=True
   tecnico  : U+0054 U+0065 U+0072 U+0065 U+0073 U+00F3 U+0070 U+006F U+006C U+0069 U+0073
   informada: U+0054 U+0065 U+0072 U+0065 U+0073 U+00F3 U+0070 U+006F U+006C U+0069 U+0073
   OrdinalIgnoreCase=True   CompareInfo(IgnoreCase|IgnoreNonSpace)=True
informada="teresópolis"
   OrdinalIgnoreCase=True   CompareInfo(IgnoreCase|IgnoreNonSpace)=True
informada="  Teresópolis  " (após Trim)
   OrdinalIgnoreCase=True   CompareInfo(IgnoreCase|IgnoreNonSpace)=True
informada="Teresopolis" len=11
   informada: U+0054 U+0065 U+0072 U+0065 U+0073 U+006F U+0070 U+006F U+006C U+0069 U+0073
   OrdinalIgnoreCase=False  CompareInfo(IgnoreCase|IgnoreNonSpace)=True
informada="TERESOPOLIS" len=11
   OrdinalIgnoreCase=False  CompareInfo(IgnoreCase|IgnoreNonSpace)=True
informada="Teresópolis" (o + U+0301) len=12 IsNormalized(FormC)=False
   informada: U+0054 U+0065 U+0072 U+0065 U+0073 U+006F U+0301 U+0070 ...
   OrdinalIgnoreCase=False  CompareInfo(IgnoreCase|IgnoreNonSpace)=True
```

### Redução do espaço de busca (Cap. 15, p. 207)

1. Caixa e espaços funcionam, e por isso H1 e H2 saíram.
2. O critério isolado está correto, e por isso H5 saiu.
3. Sobraram o acento e a forma Unicode, que têm o mesmo mecanismo: a comparação é por **ponto de código**.

---

## 4. E04 — Técnicas de depuração aplicadas

| Técnica | Como foi aplicada | Evidência produzida |
|---|---|---|
| **Teste de caracterização** (Cap. 15, p. 211) | `MatchingLocalizacaoTests` escrito antes da correção; **antes: falha / depois: passa** | 4 falhas e 7 aprovações em `cdf1ce0` |
| **Logs / saída de observação** (Cap. 15, p. 210) | Probe com `ITestOutputHelper` imprimindo pontos de código e o resultado de cada comparação | Saída da seção 3 |
| **Inspeção de variáveis** (Cap. 15, p. 208) | Os mesmos valores que uma janela de observação mostraria no ponto da comparação: texto do técnico, texto informado, pontos de código, normalização | Saída da seção 3 |

Não foi usado depurador interativo com *breakpoint* (a sessão rodou em um contêiner sem IDE). A probe imprime os mesmos valores que seriam observados na pausa e, por isso, a inspeção de variáveis foi feita por saída de observação, e não por suspensão da execução.

---

## 5. E05 — Causa raiz, correção e prova de eliminação

### Sintoma, consequência e causa (Cap. 15, p. 215)

```text
Sintoma:      MesmaCidade = false para "Teresopolis".
Consequência: o técnico local perde 30 pontos e pode ser ultrapassado no ranking.
Causa raiz:   a regra de negócio "mesma cidade" estava implementada como
              igualdade de texto por ponto de código (OrdinalIgnoreCase).
              "ó" (U+00F3) e "o" (U+006F) são pontos de código diferentes, e a
              forma decomposta "o" + U+0301 também. Quem digita sem acento (ou
              cola texto decomposto) não é reconhecido.
```

### Não confundir causa com localização (Cap. 15, p. 216)

A **localização** é a linha em `MatchingService.GerarRankingAsync` que chama `string.Equals(..., OrdinalIgnoreCase)`. A **causa** é a escolha de uma comparação que não representa a regra de negócio. Trocar só a linha poderia deixar a regra espalhada; essa é a razão da decisão abaixo.

### A menor correção coerente (Cap. 15, p. 212)

A correção **mínima** seria trocar a comparação na própria linha por `CompareInfo.Compare(..., IgnoreCase | IgnoreNonSpace)`. Essa alternativa foi **avaliada e rejeitada** por dois motivos registrados em [`analise-modelo.md`](analise-modelo.md), decisão 2:

1. `IgnoreNonSpace` depende de ICU. Em modo de globalização invariante o defeito voltaria em silêncio.
2. A pergunta "o técnico atende nesta cidade?" pertence ao `Tecnico`.

Por isso a correção coerente com a causa ficou um pouco maior que uma linha: o diff altera 3 arquivos de produção e 2 de teste (`revisao-alteracao.md`), e cada arquivo tem uma justificativa. Esse custo é reconhecido, e a especificação (`especificacao-dscode.md`) delimitou o escopo antes da implementação.

### Correção aplicada

Commit `10fde3a` — `fix(matching): reconhece mesma cidade ignorando acentos, caixa e espacos`:

- `Models/ComparacaoTextual.cs` (novo): normaliza por FormD, remove marcas de acento e ignora a caixa.
- `Models/Tecnico.cs`: método `AtendeNaCidade(string?)`.
- `Services/Matching/MatchingService.cs`: passa a perguntar ao técnico.

### Prova de que o comportamento incorreto foi eliminado

Repetido o **cenário original** (mesmos dados, mesma chamada) no commit da correção:

```text
dotnet test --filter "FullyQualifiedName~MatchingLocalizacaoTests"
Passed! - Failed: 0, Passed: 11, Total: 11
```

`MesmaCidade = true` e `Destaques` contém "Atende na mesma cidade" para `Teresopolis`, `TERESOPOLIS` e a forma decomposta. O técnico local volta a ficar 30 pontos à frente (`TecnicoDaMesmaCidadeSemAcentoDeveFicarNaFrenteNoRanking`).

### Não regressão (Cap. 15, p. 213)

| Verificação | Resultado |
|---|---|
| Teste que reproduz o defeito (`MatchingLocalizacaoTests`) | 11/11 aprovados |
| Cidade realmente diferente / vazia / nula continua sem bônus | aprovado (`CidadeDiferenteOuVaziaNaoDeveContarComoMesmaCidade`) |
| Pontuação de especialidade e experiência inalterada | `MatchingRankingTests` aprovados |
| Seleção, aceite e recusa | `MatchingTests` aprovados |
| Suíte completa | 167/167 aprovados no commit `10fde3a` (eram 134 antes das alterações) |
| Valor armazenado da cidade não é modificado | `TecnicoTests.AtendeNaCidade_NaoDeveAlterarACidadeArmazenada` |
| Nenhum teste existente foi alterado | `git diff 3e65604..HEAD -- '*Tests.cs'` mostra apenas arquivos novos e o acréscimo no fim de `TecnicoTests.cs` |

---

## 6. E06 — Antes e depois, e comparação de técnicas

### Antes × depois

| | Antes (`cdf1ce0`) | Depois (`10fde3a`) |
|---|---|---|
| `Teresopolis` → mesma cidade | `false` | `true` |
| `TERESOPOLIS` → mesma cidade | `false` | `true` |
| Forma decomposta → mesma cidade | `false` | `true` |
| `Petrópolis`, vazio, nulo → mesma cidade | `false` | `false` |
| `MatchingLocalizacaoTests` | 4 falhas, 7 aprovados | 11 aprovados |
| Suíte completa | 134 + 11 (4 falhando) | 167 aprovados |

### Técnica utilizada × alternativa (critérios do Cap. 16, p. 222)

**Técnica utilizada:** teste de caracterização + saída de observação (probe).
**Alternativa:** *breakpoint* com inspeção de variáveis e execução passo a passo.

| Critério | Teste de caracterização + probe | Breakpoint + passo a passo |
|---|---|---|
| **Alcance** | Cobre o caminho completo do ranking até o resultado final (serviço → repositório → critérios) | Cobre o ponto de pausa e o que o depurador alcança a partir dele; o efeito persistido exige outra consulta |
| **Precisão** | Alta: separa caixa, espaços, acento e Unicode em casos distintos, e cada um responde a uma hipótese | Alta no valor de uma variável em um instante; para separar seis grafias seria preciso repetir a sessão seis vezes |
| **Custo** | Escrever os casos uma vez; custo baixo e já amortizado como teste de regressão | Baixo para uma grafia; cresce com o número de grafias |
| **Intrusividade** | Baixa: não interfere no código de produção | Suspende a execução, mas aqui não alteraria o resultado (defeito determinístico) |
| **Repetibilidade** | **Alta:** qualquer pessoa reproduz com um comando | Baixa: depende de a pessoa refazer os passos na IDE |
| **Risco** | Baixo (a probe não foi commitada, para não registrar dados em log permanente) | Baixo, mas o depurador permite alterar valores e mascarar a causa (Cap. 15, p. 208) |

**Fundamentação:** o defeito é **determinístico**, ocorre em um **método curto** e tem várias hipóteses **separáveis por entrada**. O Cap. 15 (p. 215) afirma que, nesses casos, "o teste de unidade pode reproduzir o problema de forma muito mais eficiente do que iniciar toda a aplicação", e o Cap. 16 (p. 224) recomenda breakpoint quando "queremos descobrir qual ramo foi executado" ou "acompanhar uma transição entre poucas chamadas". Aqui o ramo era conhecido (a comparação retornava falso) e a dúvida era **por que**; a resposta estava nos pontos de código, e a saída de observação os mostrou de uma vez para todos os casos.

**Recomendação:** para defeitos determinísticos de regra, começar pelo teste de caracterização; usar *breakpoint* quando o ramo ou a sequência de chamadas for a dúvida; usar logs estruturados quando o defeito for intermitente ou ocorrer fora do ambiente de desenvolvimento. Mudar de estratégia se o teste passar com o defeito ainda presente na aplicação, caso em que o espaço de busca se desloca para integração e configuração.

**Limite desta comparação:** a alternativa (*breakpoint*) **não foi executada** nesta investigação; a comparação é analítica, baseada nos critérios do Cap. 16, e não em uma segunda medição.

---

## 7. Lições incorporadas

- A regra "mesma cidade" agora tem testes com grafias diferentes, e não só com a mesma grafia nos dois lados.
- A correção foi especificada antes de ser implementada ([`especificacao-dscode.md`](especificacao-dscode.md)) e inspecionada depois ([`revisao-alteracao.md`](revisao-alteracao.md)).
