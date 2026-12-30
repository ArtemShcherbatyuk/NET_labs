using System.ComponentModel.DataAnnotations;
using Shop.BLL.Common;
using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace Shop.Api.Errors;

public class AppExceptionHandler : IExceptionHandler
{
    private readonly IProblemDetailsService _problemDetails;
    private readonly ILogger<AppExceptionHandler> _logger;

    public AppExceptionHandler(IProblemDetailsService problemDetails, ILogger<AppExceptionHandler> logger)
    {
        _problemDetails = problemDetails;
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(HttpContext context, Exception exception, CancellationToken ct)
    {
        var (status, title) = exception switch
        {
            ValidationException => (StatusCodes.Status400BadRequest, "Некоректні дані"),
            NotFoundException => (StatusCodes.Status404NotFound, "Запис не знайдено"),
            ForbiddenException => (StatusCodes.Status403Forbidden, "Доступ заборонено"),
            ConflictException => (StatusCodes.Status409Conflict, "Конфлікт зі станом даних"),
            BusinessRuleException => (StatusCodes.Status422UnprocessableEntity, "Порушено правило предметної області"),
            _ => (StatusCodes.Status500InternalServerError, "Внутрішня помилка сервера"),
        };

        var isServerError = status == StatusCodes.Status500InternalServerError;
        if (isServerError)
        {
            _logger.LogError(exception, "Необроблений виняток під час {Method} {Path}",
                context.Request.Method, context.Request.Path);
        }
        else
        {
            _logger.LogWarning("{Status}: {Message}", status, exception.Message);
        }

        context.Response.StatusCode = status;
        return await _problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = context,
            Exception = exception,
            ProblemDetails = new ProblemDetails
            {
                Status = status,
                Title = title,
                Detail = isServerError ? null : exception.Message,
            },
        });
    }
}
