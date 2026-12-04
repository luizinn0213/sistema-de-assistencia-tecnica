# Revisão de código — correção da regra "mesma cidade" (DEF-001)

> Itens C01 a C06 da AV2 · Base teórica: Cap. 12 — *Defina o ponto de comparação* (p. 153), *Inventário antes da leitura detalhada* (p. 153), *Anatomia de um diff* (p. 155), *Mudança fora do escopo* (p. 156), *Impacto local e impacto transitivo* e *Contratos merecem atenção especial* (p. 157), *Analisando encapsulamento no diff* (p. 158), *Inspeção orientada por requisito* (p. 164), *Um parecer técnico precisa separar fatos de julgamento* (p. 165), *Uma sequência prática de inspeção* (p. 166).

Esta revisão segue a sequência prática do Cap. 12 (p. 166) e foi feita **depois** da implementação, a partir do estado real do repositório e não do resumo de quem implementou. Origem do pedido: [`especificacao-dscode.md`](especificacao-dscode.md). Causa do defeito: [`registro-depuracao.md`](registro-depuracao.md).

> A inspeção abaixo foi executada na sessão de desenvolvimento assistido que implementou a mudança. Todos os comandos estão registrados para que qualquer integrante do grupo possa repeti-los e confirmar cada afirmação.

---

## 1. C01 — Alteração funcional identificável no Git, com diff

| Campo | Valor |
|---|---|
| Alteração | `fix(matching): reconhece mesma cidade ignorando acentos, caixa e espacos` |
| Commit | `10fde3a` |
| Regra / comportamento do domínio | Regra de matching "técnico atende na mesma cidade" (30 pontos), corrigindo DEF-001 |
| Tipo | **Alteração funcional** (muda comportamento contratado), e não refatoração |
| Ponto de comparação | `10fde3a^` = `2994abc` (estado imediatamente anterior, já com a especificação e o teste de caracterização) |
| Linha de base do defeito | `3e65604` |

Comandos para localizar e reproduzir o diff:

```bash
git log --oneline 3e65604..10fde3a
git show --stat 10fde3a
git diff 10fde3a^ 10fde3a -- backend/Assistencia.Api
```

Histórico real do trabalho (ordem cronológica):

```text
cdf1ce0 test: caracteriza defeito DEF-001 de localizacao no matching      (falha de propósito)
2994abc docs: especifica a correcao do DEF-001 para o agente de codigo
10fde3a fix(matching): reconhece mesma cidade ignorando acentos, caixa e espacos
```

O diff completo do código de produção está no [Apêndice](#apêndice--diff-do-código-de-produção).

---

## 2. C02 — A alteração corresponde a um requisito ou regra

Inspeção orientada por requisito (Cap. 12, p. 164): para cada requisito, onde ele é recebido, decidido, testado e exposto.

| Requisito / regra | Onde está implementado | Verificação |
|---|---|---|
| REQ-LOC-001 — `Teresopolis`, `TERESOPOLIS` e `teresópolis` reconhecidas | `ComparacaoTextual.Normalizar` (remove marcas de acento, `ToUpperInvariant`) | `MatchingLocalizacaoTests.MesmaCidadeDeveIgnorarCaixaEspacosEAcentos` e `ComparacaoTextualTests` |
| REQ-LOC-002 — espaços nas bordas | `Normalizar`: `texto.Trim()` | caso `"  Teresópolis  "` nos mesmos testes |
| REQ-LOC-003 — forma decomposta (`o` + `U+0301`) | `Normalize(NormalizationForm.FormD)` | caso `"Teresópolis"` |
| REQ-LOC-004 / REG-LOC-002 — cidades diferentes, vazias ou nulas não coincidem | `SaoEquivalentes`: `a.Length > 0 && Equals(a, b)` | `CidadeDiferenteOuVaziaNaoDeveContarComoMesmaCidade`, `ComparacaoTextualTests` |
| REQ-LOC-005 — a decisão pertence a `Tecnico` | `Tecnico.AtendeNaCidade`; `MatchingService` só chama o método | `TecnicoTests.AtendeNaCidade_*` |
| INV-LOC-001 — valor armazenado não muda | `Normalizar` devolve um novo texto e não grava nada | `TecnicoTests.AtendeNaCidade_NaoDeveAlterarACidadeArmazenada`, `ComparacaoTextualTests.NormalizarNaoDeveAlterarOTextoOriginal` |
| INV-LOC-002 — pesos de pontuação inalterados | nenhum arquivo de critério foi tocado | `MatchingRankingTests` (inalterado, aprovado) |

**Comportamento observado (execução real):**

```text
Entrada:  cidade informada "Teresopolis"; técnico em "Teresópolis"
Esperado: MesmaCidade = true, destaque "Atende na mesma cidade", +30 pontos
Observado em 3e65604 / cdf1ce0: MesmaCidade = false (4 testes falham)
Observado em 10fde3a:           MesmaCidade = true  (11/11 aprovados)
```

---

## 3. C03 — Análise dos arquivos modificados e do escopo

Inventário feito **antes** da leitura detalhada (Cap. 12, p. 153):

```bash
git status --short
git diff --name-status 10fde3a^ 10fde3a
git diff --stat 10fde3a^ 10fde3a
git diff --check 10fde3a^ 10fde3a
```

Saída real:

```text
A  backend/Assistencia.Api.Tests/ComparacaoTextualTests.cs       +42
M  backend/Assistencia.Api.Tests/TecnicoTests.cs                  +27 -1
A  backend/Assistencia.Api/Models/ComparacaoTextual.cs            +46
M  backend/Assistencia.Api/Models/Tecnico.cs                       +9
M  backend/Assistencia.Api/Services/Matching/MatchingService.cs    +1 -5
(git diff --numstat; git diff --check sem problemas de espaços ou marcadores de conflito)
```

Atenção do Cap. 12 (p. 154): arquivos ainda **não rastreados** aparecem em `git status` como `??`, mas não aparecem em `git diff`. Por isso o inventário foi conferido **depois do commit**, com `git diff --name-status`, que lista também os arquivos novos (`A`). Um `git diff` vazio antes do `git add` não significaria que nada mudou.

### Previsto × real

| Arquivo | Previsto na especificação (seção 7) | Finalidade da alteração |
|---|---|---|
| `Models/ComparacaoTextual.cs` | Sim | Novo: normalização e equivalência de textos |
| `Models/Tecnico.cs` | Sim | Novo método `AtendeNaCidade`, sem alterar membros existentes |
| `Services/Matching/MatchingService.cs` | Sim | Substitui 5 linhas de comparação por 1 chamada |
| `Tests/ComparacaoTextualTests.cs` | Sim | Novo: testes unitários da regra |
| `Tests/TecnicoTests.cs` | Sim | Acréscimo de testes ao final da classe |

### Mudanças fora do escopo

**Nenhuma.** Os 5 arquivos coincidem exatamente com a lista da especificação. Verificações feitas:

- Nenhuma migration, DTO, controller, frontend ou pacote NuGet foi alterado (`git diff --name-status` não os lista).
- Nenhum critério de pontuação (`CriterioEspecialidade`, `CriterioExperiencia`, `CriterioLocalizacao`) nem o contrato `ICriterioPontuacaoMatching` foi tocado.
- **A única linha removida em `TecnicoTests.cs`** é a chave `}` final da classe, que se desloca para depois dos testes novos. Nenhum teste existente foi alterado ou enfraquecido (Cap. 12, p. 165: "confirme que o teste não foi enfraquecido").
- O teste de caracterização `MatchingLocalizacaoTests.cs` foi commitado antes (`cdf1ce0`) e **não foi alterado** no commit da correção.

---

## 4. C04 — Impacto da alteração, com verificação

### Impacto local (Cap. 12, p. 157)

- `Tecnico`: ganha o método público `AtendeNaCidade(string?)`. Nenhuma assinatura existente muda.
- `MatchingService.GerarRankingAsync`: o cálculo de `mesmaCidade` agora delega ao `Tecnico`.
- `ComparacaoTextual`: classe nova, sem dependências além da biblioteca padrão.

### Impacto transitivo: quem depende destes contratos

| Contrato | Consumidores encontrados (`grep`) | Efeito |
|---|---|---|
| `IMatchingService.GerarRankingAsync` | `MatchingController` (`GET /api/matching/tecnicos`) | Mesma assinatura; muda apenas o valor de `MesmaCidade` em casos de acento. O frontend consome `mesmaCidade` em `types/Matching.ts` como `boolean` e não precisa mudar. |
| `ContextoPontuacaoMatching.MesmaCidade` | `CriterioLocalizacao` | Continua booleano; só passa a ser `true` em mais casos corretos. |
| `Tecnico.CidadeAtendimento` | `TecnicosController`, DTOs, `AtualizarDados` | **Não muda**: o valor armazenado continua com `Trim()` e a normalização vale só para comparar (INV-LOC-001). |
| Persistência (EF / migrations) | — | Nenhuma alteração de esquema. |
| `ICriterioPontuacaoMatching` | três critérios | Contrato preservado. |

Efeito observável no usuário: o ranking passa a dar o bônus de localização a técnicos que antes eram ignorados por diferença de acento. A ordenação pode mudar e **essa mudança é a correção pretendida**.

### Verificação

| Verificação | Comando | Resultado |
|---|---|---|
| Compilação | `dotnet build backend/Assistencia.Api/Assistencia.Api.csproj` | sem erros |
| Testes da regra | `dotnet test --filter FullyQualifiedName~MatchingLocalizacaoTests` | 11/11 |
| Regressão do matching | `MatchingRankingTests`, `MatchingTests` | aprovados |
| Suíte completa no commit `10fde3a` | `dotnet test backend/Assistencia.Api.Tests` | 167/167 |
| Sensibilidade dos testes | checkout `cdf1ce0` (antes da correção) | 4 falhas, 7 aprovados |

O Cap. 12 (p. 161) lembra que "compila" e "testes passaram" são evidências **parciais**. Por isso a conclusão do C06 também se apoia nos requisitos e na leitura do diff, e não só no resultado dos testes.

---

## 5. C05 — Avaliação por propriedades de POO

| Propriedade | Fato observado no diff | Consequência |
|---|---|---|
| **Encapsulamento** | A regra usa `CidadeAtendimento` **dentro** de `Tecnico` (que mantém `private set`). O serviço deixa de ler a cidade e de manipular o texto (`.Trim()`, `Equals`). `ComparacaoTextual` não altera o valor original (INV-LOC-001). | O modo de comparar fica protegido em um ponto. Nada abriu setter nem tornou público um campo. Diferente do exemplo ruim do Cap. 12 (p. 158), nenhuma visibilidade foi ampliada. |
| **Responsabilidades** | `MatchingService` ordena e soma. `Tecnico` decide se atende na cidade. `ComparacaoTextual` normaliza texto. | Cada classe responde a uma pergunta que lhe pertence ("Tell, don't ask"). |
| **Coesão** | `ComparacaoTextual` tem duas funções relacionadas (`Normalizar`, `SaoEquivalentes`). As cinco linhas de comparação saíram do serviço. | `MatchingService` ficou menor (−4 linhas líquidas) e mais focado. |
| **Acoplamento** | O serviço passou a depender só de `Tecnico.AtendeNaCidade`. `Tecnico` depende de `ComparacaoTextual` (estática, sem estado, na biblioteca padrão). | Reduziu a dependência do serviço em detalhes de texto. **Custo:** `Tecnico` ganhou uma dependência estática, aceitável por ser pura e sem estado. |
| **Polimorfismo (preservado)** | `ICriterioPontuacaoMatching` e as três implementações não foram tocadas. A correção alimenta `ContextoPontuacaoMatching.MesmaCidade` sem criar `if` por tipo de critério. | A abstração existente foi preservada (Cap. 12, p. 159: "duplicação por tipo concreto"). Nada reintroduziu ramificações por tipo. |

---

## 6. C06 — Parecer técnico: decisão documentada

Separação entre fato, requisito, consequência e correção (Cap. 12, p. 165):

| Fato observado | Requisito relacionado | Consequência técnica | Correção / ação |
|---|---|---|---|
| `MatchingService` agora chama `tecnico.AtendeNaCidade(cidade)` | REQ-LOC-005 | A regra tem um dono; o serviço não manipula mais texto | Nenhuma |
| `ComparacaoTextual` normaliza por FormD e remove marcas `NonSpacingMark` | REQ-LOC-001 a 003 | Não depende de ICU; mesmo resultado em modo invariante | Nenhuma |
| Espaços **internos** múltiplos (`"Nova  Friburgo"` com dois espaços) não são colapsados | Não há requisito | Duas grafias com espaçamento interno diferente não coincidem | **Limitação conhecida**, registrada abaixo; não corrigida para respeitar o escopo |
| `ComparacaoTextual` ignora acento de qualquer letra, e não só de português | Uso restrito a nomes de cidade | Inadequada para senhas ou identificadores | Comentário da classe delimita o uso (`analise-modelo.md`, decisão 2) |
| 5 arquivos alterados, todos previstos | CA-LOC-005 | Sem mudança fora do escopo | Nenhuma |
| Nenhum teste existente foi alterado | CA-LOC-004 | Sem enfraquecimento de testes | Nenhuma |

### Decisão

> **ACEITAR** a alteração `10fde3a`, com a limitação conhecida abaixo registrada.

**Fundamentos:**

- **Requisitos:** REQ-LOC-001 a 005, REG-LOC-001/002 e INV-LOC-001/002 estão atendidos e rastreados (seção 2).
- **Código:** o diff é pequeno, coerente com a causa raiz e dentro do escopo da especificação (seções 3 e 5).
- **Resultados de verificação:** 11/11 nos testes da regra; 167/167 na suíte completa; os testes de caracterização falham no estado anterior (seção 4).

**Limitações e pendências (não bloqueiam a aceitação):**

1. Espaços internos repetidos não são colapsados. Pode ser tratado em evolução futura, com requisito próprio.
2. A cidade continua sendo gravada com a grafia digitada; só a comparação é tolerante.
3. A revisão foi executada na sessão de desenvolvimento assistido; recomenda-se que um integrante do grupo repita os comandos das seções 1, 3 e 4.

---

## Apêndice — Diff do código de produção

`git diff 10fde3a^ 10fde3a -- backend/Assistencia.Api`

```diff
diff --git a/backend/Assistencia.Api/Models/ComparacaoTextual.cs b/backend/Assistencia.Api/Models/ComparacaoTextual.cs
new file mode 100644
--- /dev/null
+++ b/backend/Assistencia.Api/Models/ComparacaoTextual.cs
@@ -0,0 +1,46 @@
+using System.Globalization;
+using System.Text;
+
+namespace Assistencia.Api.Models;
+
+/// <summary>
+/// Compara textos digitados por pessoas ignorando caixa, espaços nas bordas
+/// e acentos (REG-LOC-001). A normalização vale apenas para comparar: o
+/// valor original nunca é alterado (INV-LOC-001).
+/// </summary>
+public static class ComparacaoTextual
+{
+    public static string Normalizar(string? texto)
+    {
+        if (string.IsNullOrWhiteSpace(texto))
+        {
+            return string.Empty;
+        }
+
+        // FormD separa a letra base da marca de acento ("ó" -> "o" + U+0301).
+        // A decomposição é feita pela plataforma e não depende de ICU.
+        var decomposto = texto.Trim().Normalize(NormalizationForm.FormD);
+
+        var normalizado = new StringBuilder(decomposto.Length);
+
+        foreach (var caractere in decomposto)
+        {
+            if (CharUnicodeInfo.GetUnicodeCategory(caractere)
+                != UnicodeCategory.NonSpacingMark)
+            {
+                normalizado.Append(caractere);
+            }
+        }
+
+        return normalizado.ToString().ToUpperInvariant();
+    }
+
+    public static bool SaoEquivalentes(string? primeiro, string? segundo)
+    {
+        var a = Normalizar(primeiro);
+        var b = Normalizar(segundo);
+
+        // REG-LOC-002: texto vazio não é equivalente a nada.
+        return a.Length > 0 && string.Equals(a, b, StringComparison.Ordinal);
+    }
+}
diff --git a/backend/Assistencia.Api/Models/Tecnico.cs b/backend/Assistencia.Api/Models/Tecnico.cs
@@ -75,6 +75,15 @@ public class Tecnico
             estadoAtendimento.Trim().ToUpperInvariant();
     }
 
+    // REQ-LOC-005: quem conhece a cidade de atendimento decide se atende
+    // na cidade informada. Ignora caixa, espaços e acentos.
+    public bool AtendeNaCidade(string? cidade)
+    {
+        return ComparacaoTextual.SaoEquivalentes(
+            CidadeAtendimento,
+            cidade);
+    }
+
     public void Ativar()
     {
         Ativo = true;
diff --git a/backend/Assistencia.Api/Services/Matching/MatchingService.cs b/backend/Assistencia.Api/Services/Matching/MatchingService.cs
@@ -40,11 +40,7 @@ public class MatchingService : IMatchingService
             var vinculo = tecnico.TecnicoEspecialidades
                 .First(te => te.EspecialidadeId == especialidadeId);
 
-            var mesmaCidade = !string.IsNullOrWhiteSpace(cidade) &&
-                              string.Equals(
-                                  tecnico.CidadeAtendimento.Trim(),
-                                  cidade.Trim(),
-                                  StringComparison.OrdinalIgnoreCase);
+            var mesmaCidade = tecnico.AtendeNaCidade(cidade);
 
             var contexto = new ContextoPontuacaoMatching
             {
```
