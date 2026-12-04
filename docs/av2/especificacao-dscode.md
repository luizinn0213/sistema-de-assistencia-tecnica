# Especificação para o DsCode — Correção da localização no matching (DEF-001)

> Item G02 da AV2 · Base teórica: Cap. 10 (*Contexto para um agente*, p. 127; *Um pedido de plano bem delimitado*, p. 127) e Cap. 12 (*Inspeção orientada por requisito*, p. 164; *Correções devem ser delimitadas*, p. 165).

Esta especificação foi escrita **antes** da implementação, a partir da causa raiz confirmada em [`registro-depuracao.md`](registro-depuracao.md). Ela é o pedido entregue ao agente de código (DsCode). A inspeção do resultado está em [`revisao-alteracao.md`](revisao-alteracao.md).

| Campo | Valor |
|---|---|
| Alteração funcional | Reconhecer a "mesma cidade" ignorando caixa, espaços nas bordas e acentos |
| Defeito de origem | DEF-001 |
| Estado de referência | commit `3e65604` (linha de base do defeito) e `cdf1ce0` (testes de caracterização que falham) |
| Branch | `claude/laughing-hopper-850u2v` |
| Agente executor | Agente de código assistido por IA. Nesta entrega a execução foi feita com o Claude Code; a sessão está registrada no trailer `Claude-Session` dos commits. |

## 1. Problema

O ranking de técnicos concede 30 pontos quando o técnico atende na mesma cidade da solicitação (`CriterioLocalizacao`). A comparação feita em `MatchingService` é `string.Equals(..., StringComparison.OrdinalIgnoreCase)`, que trata `ó` e `o` como letras diferentes. Um cliente que digita `Teresopolis` não é reconhecido como estando em `Teresópolis`, o técnico local perde 30 pontos e um técnico de outra cidade pode ficar à frente no ranking.

## 2. Objetivo

Fazer com que a decisão "o técnico atende na cidade informada?" ignore diferenças de caixa, espaços nas bordas e acentuação, sem alterar nenhuma outra regra de pontuação.

## 3. Requisitos

| ID | Requisito |
|---|---|
| REQ-LOC-001 | `Teresopolis`, `TERESOPOLIS` e `teresópolis` devem ser reconhecidas como a mesma cidade de um técnico cadastrado em `Teresópolis`. |
| REQ-LOC-002 | Espaços nas bordas da cidade informada não devem impedir o reconhecimento. |
| REQ-LOC-003 | A forma Unicode decomposta (`o` + `U+0301`) deve ser reconhecida da mesma forma que a composta (`ó`). |
| REQ-LOC-004 | Cidades realmente diferentes (`Petrópolis`, `Teresopolis do Sul`), vazias ou nulas **não** podem ser reconhecidas como a mesma cidade. |
| REQ-LOC-005 | A decisão pertence ao objeto `Tecnico` (método `AtendeNaCidade`), e não ao serviço de ranking. |

## 4. Regras e invariantes

| ID | Regra / invariante |
|---|---|
| REG-LOC-001 | Dois nomes de cidade são equivalentes quando, após `Trim`, decomposição Unicode (FormD), remoção das marcas de acento e comparação sem diferença de caixa, são iguais. |
| REG-LOC-002 | Cidade informada nula, vazia ou só com espaços nunca é equivalente a nenhuma cidade. |
| INV-LOC-001 | O valor armazenado em `Tecnico.CidadeAtendimento` não é alterado pela comparação (a normalização só vale para comparar). |
| INV-LOC-002 | A pontuação de especialidade (50) e de experiência não muda. O bônus de localização continua sendo 30. |

## 5. Critérios de aceitação

| ID | Critério | Verificação |
|---|---|---|
| CA-LOC-001 | Os 11 testes de `MatchingLocalizacaoTests` passam (hoje 4 falham). | `dotnet test --filter MatchingLocalizacaoTests` |
| CA-LOC-002 | Os 134 testes anteriores continuam passando. | `dotnet test` completo |
| CA-LOC-003 | Existem testes unitários de `Tecnico.AtendeNaCidade` e de `ComparacaoTextual` para os casos de REQ-LOC-001 a 004. | Leitura dos testes |
| CA-LOC-004 | Nenhum teste existente foi enfraquecido ou removido. | `git diff 3e65604..HEAD -- '*Tests.cs'` mostra apenas arquivos novos |
| CA-LOC-005 | O diff altera somente os arquivos previstos na seção 7. | `git diff --name-status` |

## 6. Fora do escopo (o agente não deve fazer)

- Mudar pesos de pontuação, critérios ou a interface `ICriterioPontuacaoMatching`.
- Mudar o banco, migrations, DTOs, controllers ou o frontend.
- Normalizar ou reescrever o valor salvo em `Tecnico.CidadeAtendimento`.
- Comparar estado (UF), bairro ou qualquer outro campo.
- Adicionar pacotes NuGet (a plataforma já oferece `string.Normalize` e `CharUnicodeInfo`).
- Refatorações oportunistas em outros arquivos.

## 7. Contexto fornecido ao agente (Cap. 10, p. 127)

- **Fluxo afetado:** `GET /api/matching/...` → `MatchingService.GerarRankingAsync` → `CriterioLocalizacao`.
- **Classes de domínio relacionadas:** `Tecnico` (dono da regra), `TecnicoEspecialidade`.
- **Contrato polimórfico a preservar:** `ICriterioPontuacaoMatching` e suas três implementações.
- **Persistência:** nenhuma alteração.
- **Testes relevantes:** `MatchingRankingTests`, `MatchingTests`, `TecnicoTests` e o novo `MatchingLocalizacaoTests`.
- **Comandos reais do repositório:** `dotnet build backend/Assistencia.Api/Assistencia.Api.csproj` e `dotnet test backend/Assistencia.Api.Tests/Assistencia.Api.Tests.csproj`.
- Nenhum segredo, token ou dado pessoal real é necessário.

**Arquivos previstos:**

| Arquivo | Alteração prevista |
|---|---|
| `backend/Assistencia.Api/Models/ComparacaoTextual.cs` | novo: normalização e equivalência de texto |
| `backend/Assistencia.Api/Models/Tecnico.cs` | novo método `AtendeNaCidade(string?)` |
| `backend/Assistencia.Api/Services/Matching/MatchingService.cs` | passa a perguntar ao técnico em vez de comparar strings |
| `backend/Assistencia.Api.Tests/ComparacaoTextualTests.cs` | novo |
| `backend/Assistencia.Api.Tests/TecnicoTests.cs` | testes de `AtendeNaCidade` |

## 8. Pedido entregue ao agente

```text
Corrija somente a decisão "mesma cidade" do matching, conforme REQ-LOC-001 a 005.

Fatos observados (docs/av2/registro-depuracao.md):
- OrdinalIgnoreCase diferencia U+00F3 (ó) de U+006F (o);
- caixa e espaços já funcionam; acento e forma decomposta não.

Faça:
1. criar ComparacaoTextual (normalização FormD, sem marcas de acento, sem caixa);
2. criar Tecnico.AtendeNaCidade(string?) usando essa comparação;
3. fazer MatchingService usar tecnico.AtendeNaCidade(cidade);
4. adicionar testes unitários da regra.

Preserve: assinaturas públicas existentes, ICriterioPontuacaoMatching, pesos,
persistência, controllers, DTOs, frontend e todos os testes atuais.

Não adicione pacotes e não faça refatorações adicionais.

Depois da correção: apresente os arquivos alterados, mostre o diff,
execute build e a suíte completa e informe qualquer arquivo fora da lista da seção 7.
A resposta não substitui a inspeção: o estado real do repositório é a evidência.
```

## 9. Decisões que o agente não podia tomar sozinho

| Decisão | Resolução |
|---|---|
| Usar `CompareInfo` (depende de ICU) ou normalização manual? | Normalização manual: não depende de a máquina ter ICU instalada. Registrada em `analise-modelo.md`, decisão 2. |
| A regra fica no serviço ou no domínio? | No domínio (`Tecnico`), por REQ-LOC-005. Registrada em `analise-modelo.md`, decisão 2. |
