using Microsoft.AspNetCore.Diagnostics;

namespace Assistencia.Api.Filters;

/// <summary>
/// Última fronteira da API para falhas INESPERADAS (infraestrutura, banco,
/// defeitos). Registra a exceção completa no log do servidor e devolve ao
/// cliente apenas uma mensagem genérica com código e traceId, sem expor
/// pilha, SQL, nomes de tabela ou mensagens internas.
/// </summary>
public sealed class TratadorGlobalDeExcecoes : IExceptionHandler
{
    private readonly ILogger<TratadorGlobalDeExcecoes> _logger;

    public TratadorGlobalDeExcecoes(
        ILogger<TratadorGlobalDeExcecoes> logger)
    {
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception excecao,
        CancellationToken cancellationToken)
    {
        // Requisição abandonada pelo cliente não é falha interna.
        if (excecao is OperationCanceledException)
        {
            return false;
        }

        var traceId = httpContext.TraceIdentifier;

        _logger.LogError(
            excecao,
            "Falha inesperada em {Metodo} {Caminho} (traceId {TraceId})",
            httpContext.Request.Method,
            httpContext.Request.Path.Value,
            traceId);

        httpContext.Response.StatusCode =
            StatusCodes.Status500InternalServerError;

        await httpContext.Response.WriteAsJsonAsync(
            RespostaDeErro.Criar(
                RespostaDeErro.MensagemFalhaInterna,
                RespostaDeErro.FalhaInterna,
                traceId),
            cancellationToken);

        return true;
    }
}
