namespace Assistencia.Api.Filters;

/// <summary>
/// Contrato externo das falhas da API. O campo "erro" é mantido porque o
/// frontend já o consome; "codigo" é estável para clientes e testes;
/// "traceId" correlaciona a resposta com o registro interno.
/// </summary>
public static class RespostaDeErro
{
    public const string RegraDeNegocioViolada = "REGRA_DE_NEGOCIO_VIOLADA";
    public const string EntradaInvalida = "ENTRADA_INVALIDA";
    public const string RecursoNaoEncontrado = "RECURSO_NAO_ENCONTRADO";
    public const string NaoAutorizado = "NAO_AUTORIZADO";
    public const string FalhaInterna = "FALHA_INTERNA";

    public const string MensagemFalhaInterna =
        "Não foi possível concluir a operação. " +
        "Tente novamente e, se persistir, informe o código de rastreio.";

    public static object Criar(
        string mensagem,
        string codigo,
        string traceId)
    {
        return new
        {
            erro = mensagem,
            codigo,
            traceId
        };
    }
}
