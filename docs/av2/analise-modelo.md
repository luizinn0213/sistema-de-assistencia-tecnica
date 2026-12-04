# Análise do modelo — decisões de modelagem

> Item B08 da AV2 · Base teórica: Cap. 11 — *Duas alternativas* (p. 144), *Comparando as alternativas* (p. 146), *Um roteiro de análise* (p. 150).

Cada decisão compara duas alternativas com os mesmos critérios (responsabilidades, coesão, acoplamento, encapsulamento, variação real, simplicidade e compatibilidade com o modelo existente), registra a escolha e aponta onde ela está implementada e testada. O modelo completo está em [`../modelo-classes.md`](../modelo-classes.md).

---

## Decisão 1 — Como representar os critérios de pontuação do matching

### Problema

O ranking de técnicos soma pontos por especialidade (50), experiência (10 × nível + anos, no máximo 10) e localização (30). As três regras calculam de formas diferentes, e novas regras são prováveis (por exemplo, avaliação média).

### Alternativa A — Contrato polimórfico *(escolhida)*

```text
MatchingService ──usa──> «interface» ICriterioPontuacaoMatching
                              ▲            ▲             ▲
                CriterioEspecialidade  CriterioExperiencia  CriterioLocalizacao
```

`MatchingService` recebe `IEnumerable<ICriterioPontuacaoMatching>` e soma o resultado de cada critério. Cada regra fica em uma classe própria.

### Alternativa B — Lógica concentrada no serviço

`MatchingService` calcula tudo em um único método, com condicionais por regra:

```csharp
pontos += possuiEspecialidade ? 50 : 0;
pontos += nivel * 10 + Math.Min(anos, 10);
pontos += mesmaCidade ? 30 : 0;
```

### Comparação

| Critério | A — contrato polimórfico | B — lógica no serviço |
|---|---|---|
| Variação real | Existe: as três regras diferem no cálculo e no texto de destaque | Trata a variação com condicionais |
| Responsabilidades | Uma regra por classe; o serviço só soma | O serviço concentra ranking e regras |
| Coesão | Alta em cada critério | Baixa: o serviço mistura ordenação, filtro e pontuação |
| Acoplamento | O serviço depende só do contrato | O serviço depende de todos os detalhes de cada regra |
| Novo critério | Nova classe + registro em `Program.cs`; o serviço não muda | Editar o método central e reexecutar todos os testes dele |
| Teste | Cada critério é testado isolado, sem banco | Só é possível pelo ranking completo |
| Simplicidade | Mais arquivos | Menos arquivos |
| Compatibilidade com o modelo existente | Reaproveita o padrão de injeção já usado nos serviços | — |

### Decisão e justificativa

Escolhida a **A**. A variação existe de fato (não é uma interface "para o futuro"): são três comportamentos diferentes que o serviço consome por um único contrato. A quantidade menor de arquivos da alternativa B não compensa concentrar três regras de negócio em um método que também ordena e filtra. A dependência do serviço ficou restrita ao contrato.

### Evidências

| O que | Onde |
|---|---|
| Contrato | `backend/Assistencia.Api/Services/Contracts/ICriterioPontuacaoMatching.cs` |
| Implementações | `Services/Matching/CriterioEspecialidade.cs`, `CriterioExperiencia.cs`, `CriterioLocalizacao.cs` |
| Uso pelo serviço (sem `if` por tipo) | `Services/Matching/MatchingService.cs`, laço `foreach (var criterio in _criterios)` |
| Registro por injeção | `Program.cs`, três chamadas `AddScoped<ICriterioPontuacaoMatching, ...>` |
| Testes por critério e soma | `Assistencia.Api.Tests/MatchingRankingTests.cs` |

### Consequência aceita

O contrato `Calcular(ContextoPontuacaoMatching)` recebe um contexto único. Um critério que precise de dados novos exige ampliar `ContextoPontuacaoMatching`, que é compartilhado pelos três. Aceitamos esse custo porque o contexto hoje possui quatro campos simples.

---

## Decisão 2 — Quem decide se o técnico "atende na mesma cidade" e como comparar

### Problema

A regra "mesma cidade" concede 30 pontos. A comparação original era feita dentro de `MatchingService` com `string.Equals(..., OrdinalIgnoreCase)`. O defeito **DEF-001** ([`registro-depuracao.md`](registro-depuracao.md)) mostrou que `Teresopolis` e `Teresópolis` não eram reconhecidas como iguais, porque a comparação ordinal separa `ó` de `o`.

### Alternativa A — Manter a comparação no serviço e trocar a função de comparação

`MatchingService` continuaria perguntando `cidadeDoTecnico` e `cidadeInformada` e comparando com `CompareInfo.Compare(..., IgnoreCase | IgnoreNonSpace)`.

### Alternativa B — A regra pertence ao `Tecnico` *(escolhida)*

```csharp
// Tecnico.cs
public bool AtendeNaCidade(string? cidade) =>
    ComparacaoTextual.SaoEquivalentes(CidadeAtendimento, cidade);
```

`MatchingService` apenas pergunta `tecnico.AtendeNaCidade(cidade)`. A normalização (decomposição Unicode, remoção das marcas de acento, caixa) fica em `ComparacaoTextual`, uma função estática pura.

### Comparação

| Critério | A — comparação no serviço | B — regra no `Tecnico` |
|---|---|---|
| Responsabilidades | O serviço conhece o formato da cidade de outro objeto | Quem possui `CidadeAtendimento` decide sobre ela |
| Encapsulamento | O serviço lê `CidadeAtendimento` e aplica a regra por conta própria | A regra usa o dado dentro do próprio objeto |
| Coesão | O serviço acumula regras de texto | `ComparacaoTextual` tem uma única função |
| Acoplamento | O serviço depende de `CompareInfo` e do texto do técnico | O serviço depende só de `Tecnico.AtendeNaCidade` |
| Reuso | Qualquer outro ponto que compare cidades repete a regra | A regra pode ser chamada de qualquer lugar que tenha um `Tecnico` |
| Dependência da plataforma | `IgnoreNonSpace` depende de ICU: sem ICU (modo invariante) a diferença de acento deixa de ser ignorada | `string.Normalize(FormD)` e `CharUnicodeInfo` não dependem de ICU |
| Teste | Só pelo ranking | Unitário em `Tecnico` e em `ComparacaoTextual`, mais o ranking |
| Simplicidade | Menos código | Uma classe estática a mais |

### Decisão e justificativa

Escolhida a **B**. Dois motivos técnicos, ambos verificáveis no código:

1. **Responsabilidade:** a pergunta "este técnico atende nesta cidade?" é sobre o estado do técnico. Deslocá-la para o serviço expunha o dado e espalhava a regra.
2. **Robustez:** a probe do DEF-001 mostrou `InvariantGlobalization=False` naquele ambiente, e por isso `CompareInfo` funcionaria ali. Em uma máquina em modo invariante, ele deixaria de ignorar acentos e o defeito voltaria em silêncio. A normalização manual evita essa dependência.

### Evidências

| O que | Onde |
|---|---|
| Regra no objeto | `Models/Tecnico.cs`, método `AtendeNaCidade` |
| Comparação | `Models/ComparacaoTextual.cs` |
| Serviço apenas pergunta | `Services/Matching/MatchingService.cs`, `tecnico.AtendeNaCidade(cidade)` |
| Testes unitários | `ComparacaoTextualTests.cs`, `TecnicoTests.cs` (`AtendeNaCidade_*`) |
| Testes de comportamento no ranking | `MatchingLocalizacaoTests.cs` (11 cenários; 4 falhavam antes da correção) |
| Diff da mudança | [`revisao-alteracao.md`](revisao-alteracao.md) |

### Consequência aceita

`ComparacaoTextual` ignora acentos de qualquer letra, não só os do português. Para nomes de cidade isso é desejável; se a classe for reutilizada em outro contexto (por exemplo, senhas), esse comportamento seria inadequado. Por isso o nome e o comentário da classe delimitam o uso a textos digitados por pessoas.

---

## Decisões conscientemente adiadas

| Assunto | Situação |
|---|---|
| Normalizar também a cidade no cadastro, gravando-a sem variações | Adiado: exigiria migração de dados e não é necessário para o requisito REQ-LOC-001 |
| Comparar estado (UF) junto com a cidade | Fora do escopo desta evolução (`especificacao-dscode.md`, seção 6) |
| Exceções específicas de domínio no lugar de `InvalidOperationException` | Adiado: o mapeamento atual para 409 com código estável atende o contrato externo (`tratamento-excecoes.md`) |

## Origem dos elementos introduzidos nesta evolução

| Elemento | Origem | Situação |
|---|---|---|
| `Tecnico.AtendeNaCidade` | REQ-LOC-005 (decisão 2) | Aceito |
| `ComparacaoTextual` | REG-LOC-001, REQ-LOC-001 a 003 | Aceito |
| `ICriterioPontuacaoMatching` | Variação real entre três regras (decisão 1) | Já existente; preservado |
| `RespostaDeErro`, `TratadorGlobalDeExcecoes` | D01 e D03 em `tratamento-excecoes.md` | Aceito |
| Hierarquia de exceções de domínio | Nenhum requisito atual | Rejeitado por ora |
