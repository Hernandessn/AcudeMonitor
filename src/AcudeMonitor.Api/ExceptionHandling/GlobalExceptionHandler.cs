using AcudeMonitor.Api.Validation;
using AcudeMonitor.Application.Common;
using AcudeMonitor.Application.Exceptions;
using AcudeMonitor.Domain.Exceptions;
using FluentValidation;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace AcudeMonitor.Api.ExceptionHandling;

public sealed class GlobalExceptionHandler : IExceptionHandler
{
    private readonly ILogger<GlobalExceptionHandler> _logger;
    private readonly IProblemDetailsService _problemDetailsService;

    public GlobalExceptionHandler(
        ILogger<GlobalExceptionHandler> logger,
        IProblemDetailsService problemDetailsService)
    {
        _logger = logger;
        _problemDetailsService = problemDetailsService;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        if (exception is OperationCanceledException &&
            httpContext.RequestAborted.IsCancellationRequested)
        {
            _logger.LogDebug("The request was aborted by the client.");
            return true;
        }

        if (exception is ValidationException validationException)
        {
            httpContext.Response.StatusCode = StatusCodes.Status400BadRequest;
            _logger.LogWarning("Request validation failed.");

            var errors = validationException.Errors
                .GroupBy(e => ValidationErrorKeyNormalizer.Normalize(e.PropertyName))
                .ToDictionary(
                    g => g.Key,
                    g => g.Select(e => e.ErrorMessage).ToArray()
                );

            var problemDetailsContext = new ProblemDetailsContext
            {
                HttpContext = httpContext,
                ProblemDetails = new ProblemDetails
                {
                    Title = "Invalid Request",
                    Extensions = { ["errors"] = errors },
                    Detail = "Um ou mais erros de validação foram encontrados.",
                    Status = StatusCodes.Status400BadRequest,
                    Instance = httpContext.Request.Path
                }
            };

            await _problemDetailsService.WriteAsync(problemDetailsContext);
            return true;
        }

        if (exception is NotFoundException)
        {
            httpContext.Response.StatusCode = StatusCodes.Status404NotFound;
            _logger.LogWarning("The requested resource was not found.");

            var problemDetailsContext = new ProblemDetailsContext
            {
                HttpContext = httpContext,
                ProblemDetails = new ProblemDetails
                {
                    Title = "Resource Not Found",
                    Detail = "O recurso solicitado não foi encontrado.",
                    Status = StatusCodes.Status404NotFound,
                    Instance = httpContext.Request.Path
                }
            };

            await _problemDetailsService.WriteAsync(problemDetailsContext);
            return true;
        }

        if (exception is DomainException domainException)
        {
            httpContext.Response.StatusCode = StatusCodes.Status400BadRequest;
            _logger.LogWarning("A business rule violation occurred.");

            var problemDetailsContext = new ProblemDetailsContext
            {
                HttpContext = httpContext,
                ProblemDetails = new ProblemDetails
                {
                    Title = "Invalid Request",
                    Detail = domainException.Message,
                    Status = StatusCodes.Status400BadRequest,
                    Instance = httpContext.Request.Path
                }
            };

            await _problemDetailsService.WriteAsync(problemDetailsContext);
            return true;
        }

        if (exception is DuplicateKeyException)
        {
            httpContext.Response.StatusCode = StatusCodes.Status409Conflict;
            _logger.LogWarning("A duplicate key conflict occurred.");

            var problemDetailsContext = new ProblemDetailsContext
            {
                HttpContext = httpContext,
                ProblemDetails = new ProblemDetails
                {
                    Title = "Conflict",
                    Detail = "Já existe um registro com os dados informados.",
                    Status = StatusCodes.Status409Conflict,
                    Instance = httpContext.Request.Path
                }
            };

            await _problemDetailsService.WriteAsync(problemDetailsContext);
            return true;
        }

        httpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;
        _logger.LogError(exception, "An unhandled exception occurred.");

        var internalErrorContext = new ProblemDetailsContext
        {
            HttpContext = httpContext,
            ProblemDetails = new ProblemDetails
            {
                Title = "Internal Server Error",
                Detail = "Ocorreu um erro inesperado. Tente novamente mais tarde.",
                Status = StatusCodes.Status500InternalServerError,
                Instance = httpContext.Request.Path
            }
        };

        await _problemDetailsService.WriteAsync(internalErrorContext);
        return true;
    }
}
