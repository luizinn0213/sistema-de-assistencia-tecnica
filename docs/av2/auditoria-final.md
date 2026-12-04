# Auditoria final — AV2

> Item F06 da AV2 · Base teórica: Cap. 14 — *Estados mais úteis que porcentagens* (p. 190) e *Endereço de evidência* (p. 193).

Esta auditoria cobre os **20 itens que a correção do professor marcou como não atendidos** (B06, B08, C01–C06, D01, D03, D04, E01–E06, F05, F06, G02). Os outros 20 itens foram atendidos na entrega original e **não foram reauditados um a um aqui**. O código de produção e os testes que os sustentam continuam passando (seção 3).

**Esta auditoria não atribui nota.** Ela informa, para cada item, o que foi feito, onde está a evidência e o que continua limitado. Quem avalia é o professor.

## 1. Estados usados

| Estado | Significado |
|---|---|
| **Verificado** | Existe evidência executável (teste, execução ou diff) conferida nesta sessão |
| **Documentado** | Existe o artefato pedido, mas a evidência é argumentativa, sem execução que a comprove |
| **Parcial** | Atende com uma limitação relevante, descrita na coluna "Limite" |

## 2. Itens

| Item | Evidência | Estado | Limite |
|---|---|---|---|
| **B06** Modelo de classes | [`../modelo-classes.md`](../modelo-classes.md): 31 classes e 133 membros declarados | **Verificado** | A conferência foi feita por script que busca cada classe e membro no código-fonte. Ela confirma que os nomes existem, não que as associações do diagrama estão corretas |
| **B08** Análise do modelo | [`analise-modelo.md`](analise-modelo.md): duas decisões com alternativas comparadas | **Documentado** | A análise é argumentativa. Os pontos verificáveis (a regra em `Tecnico.AtendeNaCidade`, o contrato polimórfico) estão no código e nos testes |
| **C01** Alteração identificável no Git | [`revisao-alteracao.md`](revisao-alteracao.md) §1; commit `10fde3a` | **Verificado** | — |
| **C02** Alteração ligada a requisito | `revisao-alteracao.md` §2; [`especificacao-dscode.md`](especificacao-dscode.md) | **Documentado** | — |
| **C03** Arquivos modificados e escopo | `revisao-alteracao.md` §3 (previsto × real) | **Verificado** | Conferido contra o `git diff` |
| **C04** Impacto da alteração | `revisao-alteracao.md` §4 | **Verificado** | Impacto transitivo levantado por busca no código e confirmado pela suíte completa |
| **C05** Avaliação por propriedades de POO | `revisao-alteracao.md` §5 | **Documentado** | — |
| **C06** Parecer técnico | `revisao-alteracao.md` §6 | **Parcial** | A revisão foi feita na mesma sessão do agente que escreveu a alteração. Não é uma revisão independente |
| **D01** Três situações de falha | [`tratamento-excecoes.md`](tratamento-excecoes.md) §2 | **Verificado** | — |
| **D03** Falha tratada sem ocultar nem vazar | `tratamento-excecoes.md` §4; `Filters/TratadorGlobalDeExcecoes.cs` | **Verificado** | `DbUpdateException` não tem tradução própria e cai em 500. Os controllers da AV1 mantêm 17 blocos `catch` locais (seção 4) |
| **D04** Testes das três situações | `TratamentoExcecoesTests` (8) e `RegrasDeNegocioHttpTests` (4), por HTTP | **Verificado** | A sensibilidade dos testes foi comprovada por mutação manual (§5 de `tratamento-excecoes.md`) |
| **E01** Defeito reproduzível | [`registro-depuracao.md`](registro-depuracao.md) §2; `MatchingLocalizacaoTests` | **Parcial** | O defeito é real, mas **foi encontrado durante a leitura do código**, não relatado por um usuário. Antes da correção, 4 dos 11 testes falhavam |
| **E02** Esperado × observado | `registro-depuracao.md` §2 | **Verificado** | — |
| **E03** Hipóteses e evidências | `registro-depuracao.md` §3 | **Verificado** | — |
| **E04** Técnicas de depuração | `registro-depuracao.md` §4 | **Parcial** | Teste de caracterização, saída de observação e inspeção de valores. **Não houve depurador interativo com breakpoint**, porque o ambiente não tem IDE |
| **E05** Causa raiz e correção | `registro-depuracao.md` §5; commit `10fde3a` | **Verificado** | — |
| **E06** Antes × depois e comparação de técnicas | `registro-depuracao.md` §6 | **Parcial** | O antes × depois foi medido (4 falhas → 0). A comparação entre técnicas é **analítica**: as alternativas não foram executadas |
| **F05** Matriz de rastreabilidade | [`matriz-rastreabilidade.md`](matriz-rastreabilidade.md) | **Verificado** | A matriz mostra lacunas explícitas (seção 4) |
| **F06** Auditoria final | Este documento; [`evidencias.json`](evidencias.json) | **Documentado** | Autoauditoria feita pelo mesmo agente que produziu o trabalho |
| **G02** Especificação para o agente de código | `especificacao-dscode.md` | **Parcial** | A especificação foi escrita antes da implementação, mas o agente que a executou foi o Claude Code, e não uma ferramenta chamada "DsCode" |

## 3. Execução que sustenta os estados

- Clone limpo da branch `claude/laughing-hopper-850u2v` em `310333e`: `dotnet test` → **182 aprovados, 0 falhas** (.NET SDK 10.0.115, Linux).
- Frontend: `npm ci`, `npm run lint` e `npm run build` terminaram com código 0.
- O estado dos itens acima vale para esse commit. A atualização desta documentação não altera código.

## 4. Pendências e limitações

1. **A branch ainda não está em `main`.** O trabalho está em `claude/laughing-hopper-850u2v`. Se o professor corrige a `main`, é preciso fazer o merge (nenhum pull request foi criado).
2. **Frontend sem teste de comportamento.** Apenas `lint` e `build`.
3. **R2 e R4** não têm teste pelo pipeline HTTP completo. Têm teste no controller com SQLite real. R1, R3 e R5 têm teste HTTP.
4. **`[Authorize]`** não tem teste HTTP de recusa sem token.
5. **Concorrência** em R3 não é testada nem protegida por restrição no banco.
6. **Controllers da AV1** ainda traduzem exceções localmente (17 blocos `catch` específicos).
7. **Revisão e auditoria não independentes** (C06, F06).

## 5. Sobre a nota

O professor atribuiu 5/10 (20 de 40 itens). Os 20 itens faltantes têm artefato e, na maior parte, evidência executável. Os estados **Parcial** (C06, E01, E04, E06, G02) são os mais expostos a uma avaliação mais rígida. **Não há garantia de nota 10**: a nota depende do critério do professor sobre esses itens.
