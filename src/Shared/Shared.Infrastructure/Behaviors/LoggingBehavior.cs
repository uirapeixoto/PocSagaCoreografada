using MediatR;
using Microsoft.Extensions.Logging;

namespace Shared.Infrastructure.Behaviors;

public sealed class LoggingBehavior<TRequest, TResponse>(ILogger<LoggingBehavior<TRequest, TResponse>> logger)
    : IPipelineBehavior<TRequest, TResponse>
    where TRequest : notnull
{
    public async Task<TResponse> Handle(
        TRequest request,
        RequestHandlerDelegate<TResponse> next,
        CancellationToken cancellationToken)
    {
        var requestName = typeof(TRequest).Name;
        logger.LogInformation("Iniciando processamento de {RequestName}.", requestName);

        try
        {
            var response = await next();
            logger.LogInformation("Processamento de {RequestName} concluído com sucesso.", requestName);
            return response;
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "Falha ao processar {RequestName}.", requestName);
            throw;
        }
    }
}
