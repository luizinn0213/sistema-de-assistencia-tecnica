# Modelo de Classes (AV1 e AV2)

## Objetivo

Este documento apresenta as principais classes do domínio do Sistema de Assistência Técnica: o núcleo criado na AV1 e as classes acrescentadas na AV2 (ciclo da solicitação, diagnóstico, orçamento, execução, avaliação e o contrato polimórfico de pontuação do matching).

Controllers, DTOs, páginas React e classes de configuração não aparecem no centro do modelo porque não representam conceitos principais do domínio. A seção [Evolução da AV2](#evolução-da-av2) traz o segundo diagrama. As decisões de modelagem e as alternativas descartadas estão em [`av2/analise-modelo.md`](av2/analise-modelo.md).

O modelo é uma referência contra a qual o código é inspecionado, não uma cópia dele: chaves estrangeiras, índices e configuração do EF Core estão em `Data/AppDbContext.cs`.

## Diagrama do núcleo (AV1)

```mermaid
classDiagram
    class Usuario {
        +int Id
        +string Nome
        +string Email
        +string SenhaHash
        +string Telefone
        +TipoUsuario Tipo
    }

    class Cliente {
        +int Id
        +int UsuarioId
        +string CpfCnpj
    }

    class Endereco {
        +int Id
        +int ClienteId
        +string Cep
        +string Logradouro
        +string Numero
        +string Bairro
        +string Cidade
        +string Estado
    }

    class Equipamento {
        +int Id
        +int ClienteId
        +string Tipo
        +string Marca
        +string Modelo
        +string NumeroSerie
    }

    class Tecnico {
        +int Id
        +int UsuarioId
        +string NomeExibicao
        +string DescricaoProfissional
        +string CidadeAtendimento
        +string EstadoAtendimento
        +bool Ativo
        +bool Disponivel
        +DateTime DataCadastro
        +Ativar()
        +Inativar()
        +AlterarDisponibilidade()
        +AdicionarEspecialidade()
        +DesvincularEspecialidade()
        +AtendeNaCidade() bool
    }

    class Especialidade {
        +int Id
        +string Nome
        +string Descricao
        +bool Ativa
        +Ativar()
        +Inativar()
    }

    class TecnicoEspecialidade {
        +int TecnicoId
        +int EspecialidadeId
        +NivelExperiencia NivelExperiencia
        +int AnosExperiencia
        +string Observacao
        +AlterarNivel()
        +AlterarAnosExperiencia()
        +AlterarObservacao()
    }

    class Solicitacao {
        +int Id
        +string Numero
        +string DescricaoProblema
        +StatusSolicitacao Status
        +DateTime DataCriacao
        +int ClienteId
        +int EquipamentoId
        +int EspecialidadeId
        +AlterarStatus()
        +Cancelar()
    }

    class HistoricoSolicitacao {
        +int Id
        +int SolicitacaoId
        +StatusSolicitacao StatusAnterior
        +StatusSolicitacao NovoStatus
        +DateTime DataAlteracao
    }

    class SelecaoTecnico {
        +int Id
        +int SolicitacaoId
        +int TecnicoId
        +int EspecialidadeId
        +StatusSelecaoTecnico Status
        +DateTime DataSelecao
        +DateTime DataResposta
        +Aceitar()
        +Recusar()
    }

    class HistoricoSelecaoTecnico {
        +int Id
        +int SelecaoTecnicoId
        +StatusSelecaoTecnico Status
        +string Observacao
        +DateTime DataRegistro
    }

    Usuario "1" --> "0..1" Cliente : possui perfil
    Cliente "1" *-- "0..1" Endereco : possui
    Cliente "1" *-- "0..*" Equipamento : possui
    Cliente "1" --> "0..*" Solicitacao : abre
    Solicitacao "1" *-- "0..*" HistoricoSolicitacao : registra

    Equipamento "1" --> "0..*" Solicitacao : utilizado em
    Especialidade "1" --> "0..*" Solicitacao : exigida por

    Tecnico "1" --> "0..*" TecnicoEspecialidade : possui
    Especialidade "1" --> "0..*" TecnicoEspecialidade : vinculada

    Solicitacao "1" --> "0..*" SelecaoTecnico : recebe
    Tecnico "1" --> "0..*" SelecaoTecnico : selecionado
    Especialidade "1" --> "0..*" SelecaoTecnico : compatibilidade

    SelecaoTecnico "1" *-- "1..*" HistoricoSelecaoTecnico : registra
```

## Multiplicidades

### Usuário e cliente

Um usuário pode possuir um perfil de cliente. O perfil mantém os dados específicos utilizados no sistema de assistência.

### Cliente e endereço

Um cliente pode possuir um endereço. O endereço depende do cliente ao qual está associado.

### Cliente e equipamentos

Um cliente pode possuir vários equipamentos, mas cada equipamento pertence a um único cliente.

### Técnico e especialidade

O relacionamento entre técnico e especialidade é muitos-para-muitos.

A classe `TecnicoEspecialidade` representa esse vínculo e armazena informações adicionais:

- nível de experiência;
- anos de experiência;
- observação.

### Cliente e solicitação

Um cliente pode abrir várias solicitações. Cada solicitação pertence a um único cliente.

### Equipamento e solicitação

Uma solicitação utiliza um equipamento. O equipamento deve pertencer ao cliente responsável pela solicitação.

### Especialidade e solicitação

Cada solicitação exige uma especialidade. Essa informação é utilizada para procurar técnicos compatíveis.

### Solicitação e seleção de técnico

Uma solicitação pode possuir registros de seleção de técnico. O sistema impede que existam duas seleções simultaneamente ativas para a mesma solicitação.

### Seleção e histórico

Cada seleção registra seu estado inicial e suas alterações no histórico.

## Estados principais

### Solicitação

A solicitação nasce em `Aberta` e só avança para o estado imediatamente seguinte. O cancelamento é permitido antes de `EmExecucao`. Cada alteração gera um `HistoricoSolicitacao`.

```text
Aberta → AguardandoTecnico → EmDiagnostico → OrcamentoEnviado
       → OrcamentoAprovado → EmExecucao → Concluida

(Aberta .. OrcamentoAprovado) → Cancelada
```

Detalhes e mensagens em [`av2/ciclo-solicitacao.md`](av2/ciclo-solicitacao.md).

### Seleção do técnico

```text
AguardandoResposta
        |
        +--> Aceita
        |
        +--> Recusada
```

Uma seleção que já chegou ao estado `Aceita` ou `Recusada` não pode receber uma nova resposta.

## Responsabilidades principais

### `Tecnico`

- Manter os dados profissionais.
- Controlar ativação e disponibilidade.
- Impedir que técnico inativo fique disponível.
- Controlar o vínculo com especialidades.
- Decidir se atende na cidade informada (`AtendeNaCidade`, ignorando caixa, espaços e acentos).

### `TecnicoEspecialidade`

- Representar o vínculo entre técnico e especialidade.
- Armazenar o nível de experiência.
- Armazenar e validar os anos de experiência.

### `Solicitacao`

- Representar o pedido de assistência.
- Relacionar cliente, equipamento e especialidade.
- Impedir que o cliente utilize equipamento que não lhe pertence.
- Impedir a utilização de especialidade inativa.
- Controlar o ciclo de estados e o cancelamento, registrando cada alteração no histórico.

### `SelecaoTecnico`

- Relacionar solicitação, técnico e especialidade.
- Iniciar aguardando a resposta do técnico.
- Controlar as operações de aceite e recusa.
- Impedir uma segunda resposta.

### `HistoricoSelecaoTecnico`

- Registrar o estado da seleção.
- Registrar a data da mudança.
- Guardar uma observação sobre o evento.

## Evolução da AV2

### Diagrama

```mermaid
classDiagram
    class Solicitacao
    class SelecaoTecnico
    class Tecnico
    class Cliente

    class Diagnostico {
        +int Id
        +int SolicitacaoId
        +int TecnicoId
        +string DescricaoDefeito
        +string SolucaoRecomendada
        +StatusDiagnostico Status
        +DateTime DataCriacao
        +DateTime DataConclusao
        +AlterarInformacoes()
        +Concluir()
    }

    class Orcamento {
        +int Id
        +int DiagnosticoId
        +StatusOrcamento Status
        +decimal ValorTotal
        +AdicionarItem()
        +AlterarItem()
        +RemoverItem()
        +Enviar()
        +Aprovar()
        +Rejeitar()
        +Cancelar()
    }

    class ItemOrcamento {
        +int Id
        +int OrcamentoId
        +decimal ValorTotal
        +Alterar()
    }

    class HistoricoOrcamento

    class ExecucaoServico {
        +int Id
        +int OrcamentoId
        +StatusExecucaoServico Status
        +DateTime DataInicio
        +DateTime DataConclusao
        +Iniciar()
        +Concluir()
    }

    class HistoricoExecucaoServico

    class Avaliacao {
        +int Id
        +int ExecucaoServicoId
        +int ClienteId
        +int Nota
        +string Comentario
        +DateTime DataAvaliacao
    }

    SelecaoTecnico "1" ..> "0..1" Diagnostico : só aceita cria
    Solicitacao "1" --> "0..1" Diagnostico : diagnosticada em
    Diagnostico "1" --> "0..1" Orcamento : origina
    Orcamento "1" *-- "0..*" ItemOrcamento : compõe
    Orcamento "1" *-- "1..*" HistoricoOrcamento : registra
    Orcamento "1" --> "0..1" ExecucaoServico : gera
    ExecucaoServico "1" *-- "1..*" HistoricoExecucaoServico : registra
    ExecucaoServico "1" --> "0..1" Avaliacao : avaliada por
    Cliente "1" --> "0..*" Avaliacao : faz
    Tecnico "1" --> "0..*" Diagnostico : elabora
```

### Contrato polimórfico do matching

O ranking de técnicos soma a pontuação de critérios intercambiáveis. `MatchingService` conhece apenas o contrato `ICriterioPontuacaoMatching`; cada critério é uma implementação com regra própria, registrada por injeção de dependência em `Program.cs`.

```mermaid
classDiagram
    class ICriterioPontuacaoMatching {
        <<interface>>
        +Calcular(ContextoPontuacaoMatching) ResultadoPontuacao
    }

    class CriterioEspecialidade {
        +Calcular() ResultadoPontuacao
    }

    class CriterioExperiencia {
        +Calcular() ResultadoPontuacao
    }

    class CriterioLocalizacao {
        +Calcular() ResultadoPontuacao
    }

    class ContextoPontuacaoMatching {
        +bool PossuiEspecialidade
        +NivelExperiencia NivelExperiencia
        +int AnosExperiencia
        +bool MesmaCidade
    }

    class ResultadoPontuacao {
        +int Pontos
        +string Destaque
    }

    class MatchingService {
        +GerarRankingAsync() List~TecnicoRankingDto~
    }

    class Tecnico {
        +AtendeNaCidade(string) bool
    }

    class ComparacaoTextual {
        <<static>>
        +Normalizar(string) string
        +SaoEquivalentes(string, string) bool
    }

    ICriterioPontuacaoMatching <|.. CriterioEspecialidade
    ICriterioPontuacaoMatching <|.. CriterioExperiencia
    ICriterioPontuacaoMatching <|.. CriterioLocalizacao
    MatchingService o--> "1..*" ICriterioPontuacaoMatching : soma a pontuação
    ICriterioPontuacaoMatching ..> ContextoPontuacaoMatching : recebe
    ICriterioPontuacaoMatching ..> ResultadoPontuacao : devolve
    MatchingService ..> Tecnico : pergunta AtendeNaCidade
    Tecnico ..> ComparacaoTextual : compara cidades
```

| Implementação | Regra de pontuação | Teste |
|---|---|---|
| `CriterioEspecialidade` | 50 pontos quando o técnico possui a especialidade | `MatchingRankingTests.CriterioEspecialidade_DeveAdicionar50Pontos` |
| `CriterioExperiencia` | 10 × nível (`NivelExperiencia`) + anos de experiência limitados a 10 | `MatchingRankingTests.CriterioExperiencia_DeveUsarNivelEAnos` |
| `CriterioLocalizacao` | 30 pontos quando a cidade coincide (ignorando caixa, espaços e acentos) | `MatchingRankingTests.CriterioLocalizacao_DeveAdicionar30PontosNaMesmaCidade`, `MatchingLocalizacaoTests` |

A variação é real: as três regras calculam de formas diferentes, e o serviço não possui `if` por tipo de critério. Um quarto critério exige apenas uma nova classe e um registro em `Program.cs`.

### Multiplicidades da AV2

| Relação | Multiplicidade | Materialização no código |
|---|---|---|
| Solicitação → Diagnóstico | 1 para 0..1 | índice único em `Diagnostico.SolicitacaoId` |
| Diagnóstico → Orçamento | 1 para 0..1 | índice único em `Orcamento.DiagnosticoId` |
| Orçamento → Itens | 1 para 0..* (composição) | `Cascade` em `ItemOrcamento.OrcamentoId` |
| Orçamento → Execução | 1 para 0..1 | índice único em `ExecucaoServico.OrcamentoId` |
| Execução → Avaliação | 1 para 0..1 | índice único em `Avaliacao.ExecucaoServicoId` |
| Solicitação → Histórico | 1 para 0..* (composição) | `Cascade` em `HistoricoSolicitacao.SolicitacaoId` |
| Orçamento / Execução → Histórico | 1 para 1..* (composição) | `Cascade` nas respectivas chaves |

### Estados da AV2

```text
Diagnóstico:  EmElaboracao → Concluido
Orçamento:    EmElaboracao → Enviado → Aprovado | Rejeitado    (Cancelado)
Execução:     AguardandoInicio → EmAndamento → Concluida
```

### Invariantes e objetos responsáveis

| Invariante | Objeto responsável |
|---|---|
| Técnico inativo não fica disponível | `Tecnico` |
| Equipamento pertence ao cliente da solicitação | `Solicitacao` |
| Seleção recebe uma única resposta | `SelecaoTecnico` |
| Solicitação só avança para o estado seguinte e só cancela antes da execução | `Solicitacao` |
| Somente orçamento aprovado gera execução | `ExecucaoServico` |
| Somente execução concluída é avaliada, com nota de 1 a 5 | `Avaliacao` |
| Uma execução possui no máximo uma avaliação | índice único + `AvaliacaoService` |

## Observações

O modelo mostra as classes de domínio. Pagamento e comissão não fazem parte do sistema entregue e, por isso, não aparecem no modelo.