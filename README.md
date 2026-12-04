# Sistema de Assistência Técnica

Aplicação web criada para conectar clientes que precisam de assistência técnica a profissionais disponíveis e compatíveis com o serviço solicitado.

## Funcionalidades da AV1

- Cadastro e login de clientes.
- Consulta e atualização do perfil do cliente.
- Cadastro, edição e exclusão de equipamentos.
- Cadastro e gerenciamento de técnicos.
- Cadastro e gerenciamento de especialidades.
- Vinculação de especialidades aos técnicos.
- Controle da disponibilidade do técnico.
- Abertura e consulta de solicitações.
- Busca de técnicos compatíveis.
- Seleção de técnico para uma solicitação.
- Aceite ou recusa pelo técnico.
- Histórico das mudanças de estado da seleção.

## Funcionalidades da AV2

- Ciclo de vida da solicitação com estados controlados, histórico de alterações e cancelamento.
- Ranking de técnicos por critérios de pontuação intercambiáveis (especialidade, experiência e localização, esta última ignorando caixa, espaços e acentos).
- Diagnóstico técnico, orçamento com itens, envio e aprovação ou rejeição pelo cliente.
- Execução do serviço e avaliação pelo cliente.
- Autenticação com JWT e refresh token.
- Tratamento central de falhas: regras de negócio, entrada inválida e falhas inesperadas têm respostas distintas e estáveis (`erro`, `codigo`, `traceId`), sem vazamento de detalhes internos.

## Tecnologias

### Backend

- C#
- .NET 10
- ASP.NET Core Web API
- Entity Framework Core
- SQLite
- xUnit

### Frontend

- React
- TypeScript
- Vite
- CSS

### Versionamento

- Git
- GitHub

## Pré-requisitos

Para executar o projeto, é necessário possuir:

- Git;
- .NET SDK 10;
- Node.js;
- npm.

## Como obter o projeto

```powershell
git clone https://github.com/luizinn0213/sistema-de-assistencia-tecnica.git

cd sistema-de-assistencia-tecnica
```

## Preparação do backend

Restaurar as ferramentas e dependências:

```powershell
dotnet tool restore

dotnet restore .\backend\Assistencia.Api\Assistencia.Api.csproj
```

Criar ou atualizar o banco SQLite:

```powershell
dotnet ef database update `
  --project .\backend\Assistencia.Api\Assistencia.Api.csproj `
  --startup-project .\backend\Assistencia.Api\Assistencia.Api.csproj
```

Compilar o backend:

```powershell
dotnet build .\backend\Assistencia.Api\Assistencia.Api.csproj
```

Executar os testes:

```powershell
dotnet test .\backend\Assistencia.Api.Tests\Assistencia.Api.Tests.csproj
```

Iniciar a API:

```powershell
dotnet run --project .\backend\Assistencia.Api\Assistencia.Api.csproj
```

A API utiliza o endereço:

```text
http://localhost:5141
```

O terminal da API deve permanecer aberto durante a utilização do sistema.

## Preparação do frontend

Em outro terminal, instalar as dependências:

```powershell
npm.cmd --prefix .\frontend install
```

Compilar o frontend:

```powershell
npm.cmd --prefix .\frontend run build
```

Iniciar o frontend:

```powershell
npm.cmd --prefix .\frontend run dev
```

A aplicação poderá ser acessada em:

```text
http://localhost:5173
```

O terminal do frontend também deve permanecer aberto.

Em ambientes nos quais o PowerShell não bloqueia o arquivo `npm.ps1`, os comandos podem ser executados utilizando apenas `npm`.

## Menu por perfil

O sistema abre na tela de login e só habilita as abas do perfil que entrou. A regra está em `frontend/src/navegacao.ts`.

| Perfil | Abas habilitadas |
|---|---|
| Sem login | Entrar, Criar conta de cliente, Cadastrar técnico |
| Cliente | Buscar técnicos, Meus equipamentos, Nova solicitação, Minhas solicitações, Escolher técnico, Orçamentos, Execução e avaliação, Trocar senha, Sair da conta (o perfil abre pelo avatar) |
| Técnico | Solicitações, Diagnósticos, Orçamentos, Execução e avaliação, Especialidades, Perfil técnico, Trocar senha, Sair da conta |

Esta restrição vale para a interface. Na API, apenas `AtendimentosController` e parte do `AuthController` exigem `[Authorize]`; os demais endpoints ainda não verificam o perfil.

## Fluxo de atendimento

1. Em **Cadastrar técnico**, crie uma conta profissional com e-mail e senha.
2. Entre como técnico. No **Perfil técnico**, vincule a especialidade e clique em **Ficar disponível**.
3. Em **Criar conta de cliente**, cadastre outro e-mail. Entre como cliente, cadastre um equipamento e abra uma solicitação.
4. Em **Minhas solicitações**, clique em **Escolher técnico**. Use **Buscar técnicos** para ver o ranking e escolha um profissional.
5. Entre como o técnico selecionado. Em **Solicitações**, aceite o atendimento ou use **Iniciar recusa** e **Confirmar recusa**.
6. Como cliente, use **Atualizar resposta** após a recusa para escolher outro técnico. Em **Minhas solicitações**, acompanhe o status, consulte o histórico ou cancele enquanto o serviço ainda não começou.
7. Após aceitar, use **Ir para diagnóstico**. Preencha e conclua o diagnóstico, depois use **Ir para orçamento** para montar e enviar a proposta.
8. Como cliente, abra **Orçamentos**, selecione o protocolo e aprove a proposta. Como técnico, abra **Execução e avaliação** para iniciar e concluir o serviço. Use **Atualizar atendimentos** para consultar alterações feitas na outra conta.
9. Depois da conclusão, o cliente pode dar uma nota e comentar em **Execução e avaliação**.

## Regras essenciais

1. Um técnico inativo não pode ficar disponível.
2. Uma solicitação somente pode utilizar um equipamento pertencente ao cliente.
3. Uma seleção já aceita ou recusada não pode receber uma segunda resposta.
4. A solicitação só avança para o estado seguinte e só pode ser cancelada antes de `EmExecucao`.
5. Somente uma execução concluída pode ser avaliada, com nota de 1 a 5 e no máximo uma avaliação por execução.

Os detalhes e cenários das regras 1 a 3 estão em `docs/matriz-regras.md`. A rastreabilidade das cinco regras (implementação, testes e estado verificado) está em `docs/av2/matriz-rastreabilidade.md`.

## Dados mínimos para demonstração

Para demonstrar o fluxo completo, é necessário possuir:

- um cliente cadastrado;
- um equipamento pertencente ao cliente;
- uma especialidade ativa;
- um técnico ativo e disponível;
- a especialidade vinculada ao técnico;
- uma solicitação aberta.

Os dados podem ser cadastrados por meio da própria aplicação.

## Validações do projeto

Os comandos abaixo são os mesmos em Windows, Linux e macOS (em Linux e macOS, use `npm` no lugar de `npm.cmd` e `/` no lugar de `\`). Para validar a partir de um clone limpo:

```bash
git clone https://github.com/luizinn0213/sistema-de-assistencia-tecnica.git
cd sistema-de-assistencia-tecnica
dotnet test backend/Assistencia.Api.Tests/Assistencia.Api.Tests.csproj
```

Resultado na última verificação: **182 testes aprovados, 0 falhas**. Os testes não exigem banco preparado: usam SQLite em memória.

Antes da entrega, foram utilizados os seguintes comandos:

```powershell
dotnet build .\backend\Assistencia.Api\Assistencia.Api.csproj

dotnet test .\backend\Assistencia.Api.Tests\Assistencia.Api.Tests.csproj

npm.cmd --prefix .\frontend run lint

npm.cmd --prefix .\frontend run build
```

## Limitações conhecidas

- O sistema foi preparado para execução local, com banco SQLite.
- O frontend é verificado por `lint` e `build`; não há testes automatizados de comportamento das telas.
- Os controllers da AV1 traduzem algumas falhas localmente (400 com texto simples), enquanto os demais usam o tratamento central (409 com código estável). A unificação não foi feita para não alterar o contrato usado pelo frontend.
- Espaços internos repetidos em nomes de cidade não são colapsados na comparação de localização.
- Pagamento e comissão não fazem parte do sistema entregue.
- A lista completa de lacunas verificadas está em `docs/av2/auditoria-final.md`.

## Estrutura principal

```text
backend/
  Assistencia.Api/
  Assistencia.Api.Tests/

frontend/
  src/

docs/
  proposta.md
  modelo-classes.md
  matriz-regras.md
  verificacao-av1.md
  participacao.md
  av2/
    evidencias.json
    ciclo-solicitacao.md
    tratamento-excecoes.md
    analise-modelo.md
    revisao-alteracao.md
    registro-depuracao.md
    especificacao-dscode.md
    matriz-rastreabilidade.md
    auditoria-final.md
    autenticacao-jwt/
    diagnostico-orcamento/
    execucao-avaliacao/
```

## Documentação

- Proposta do projeto: `docs/proposta.md`
- Modelo de classes: `docs/modelo-classes.md`
- Matriz das regras: `docs/matriz-regras.md`
- Registro de verificação: `docs/verificacao-av1.md`
- Participação dos integrantes: `docs/participacao.md`

### Documentação da AV2 (`docs/av2/`)

- Índice dos critérios e evidências: `docs/av2/evidencias.json`
- Especificações dos fluxos: `autenticacao-jwt/`, `diagnostico-orcamento/`, `execucao-avaliacao/` e `ciclo-solicitacao.md`
- Análise do modelo e decisões de modelagem: `docs/av2/analise-modelo.md`
- Tratamento de falhas e exceções: `docs/av2/tratamento-excecoes.md`
- Revisão de código de uma alteração (com diff): `docs/av2/revisao-alteracao.md`
- Registro de depuração de um defeito: `docs/av2/registro-depuracao.md`
- Especificação para o agente de código (DsCode): `docs/av2/especificacao-dscode.md`
- Matriz de rastreabilidade: `docs/av2/matriz-rastreabilidade.md`
- Auditoria final, com pendências: `docs/av2/auditoria-final.md`

## Integrantes

- Bernardo Awano Muniz - 06014676
- Kelvin Silva Costa - 06015489
- Karina Lussac Carneiro - 06006762
- Luiz Felipe de Oliveira Viana - 06914935
- Maria Eduarda Mendes Fidelis - 06013817

## Commit candidato

O commit candidato corresponde à versão mais recente da branch `main` no momento da entrega. O trabalho de aprimoramento da AV2 foi desenvolvido na branch `claude/laughing-hopper-850u2v` e precisa ser integrado à `main` para fazer parte da avaliação.
