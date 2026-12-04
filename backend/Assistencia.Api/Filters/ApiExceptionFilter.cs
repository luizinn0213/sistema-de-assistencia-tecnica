using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Assistencia.Api.Filters;

/// <summary>
/// Traduz as falhas CONHECIDAS (regras do domínio, entrada inválida,
/// recurso inexistente, acesso negado) para respostas HTTP estáveis.
///
/// Qualquer outra exceção NÃO é tratada aqui de propósito: continua
/// propagando até <see cref="TratadorGlobalDeExcecoes"/>, que registra o
/// detalhe internamente e devolve uma resposta genérica (D03).
/// </summary>
public class ApiExceptionFilter : IExceptionFilter
{
    private readonly ILogger<ApiExceptionFilter> _logger;

    public ApiExceptionFilter(ILogger<ApiExceptionFilter> logger)
    {
        _logger = logger;
    }

    public void OnException(
        ExceptionContext context)
    {
        var traceId = context.HttpContext.TraceIdentifier;

        var resultado = context.Exception switch
        {
            ArgumentException erro => CriarResultado(
                StatusCodes.Status400BadRequest,
                erro.Message,
                RespostaDeErro.EntradaInvalida,
                traceId),

            KeyNotFoundException erro => CriarResultado(
                StatusCodes.Status404NotFound,
                erro.Message,
                RespostaDeErro.RecursoNaoEncontrado,
                traceId),

            InvalidOperationException erro => CriarResultado(
                StatusCodes.Status409Conflict,
                erro.Message,
                RespostaDeErro.RegraDeNegocioViolada,
                traceId),

            UnauthorizedAccessException erro => CriarResultado(
                StatusCodes.Status401Unauthorized,
                erro.Message,
                RespostaDeErro.NaoAutorizado,
                traceId),

            _ => null
        };

        if (resultado is null)
        {
            return;
        }

        // Falha esperada: informativa, sem pilha e sem nível de erro.
        _logger.LogInformation(
            "Falha conhecida {Tipo} traduzida para {Status} em {Metodo} {Caminho}: {Mensagem}",
            context.Exception.GetType().Name,
            resultado.StatusCode,
            context.HttpContext.Request.Method,
            context.HttpContext.Request.Path.Value,
            context.Exception.Message);

        context.Result = resultado;
        context.ExceptionHandled = true;
    }

    private static ObjectResult CriarResultado(
        int status,
        string mensagem,
        string codigo,
        string traceId)
    {
        return new ObjectResult(
            RespostaDeErro.Criar(mensagem, codigo, traceId))
        {
            StatusCode = status
        };
    }
}
