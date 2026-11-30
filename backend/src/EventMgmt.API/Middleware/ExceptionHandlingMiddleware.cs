using System.Net;
using System.Text.Json;
using EventMgmt.Domain.Exceptions;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;

namespace EventMgmt.API.Middleware;

public class ExceptionHandlingMiddleware
{
    private readonly RequestDelegate _next;
    private readonly ILogger<ExceptionHandlingMiddleware> _logger;

    public ExceptionHandlingMiddleware(RequestDelegate next, ILogger<ExceptionHandlingMiddleware> logger)
    {
        _next = next;
        _logger = logger;
    }

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await _next(context);
        }
        catch (Exception ex)
        {
            await HandleExceptionAsync(context, ex);
        }
    }

    private async Task HandleExceptionAsync(HttpContext context, Exception ex)
    {
        var problem = new ProblemDetails
        {
            Instance = context.Request.Path
        };

        switch (ex)
        {
            case AppException appEx:
                problem.Status = appEx.StatusCode;
                problem.Title = appEx.GetType().Name.Replace("Exception", string.Empty);
                problem.Detail = appEx.Message;
                break;

            case ValidationException valEx:
                problem.Status = (int)HttpStatusCode.BadRequest;
                problem.Title = "Validation Error";
                problem.Detail = string.Join(" ", valEx.Errors.Select(e => e.ErrorMessage));
                problem.Extensions["errors"] = valEx.Errors
                    .GroupBy(e => e.PropertyName)
                    .ToDictionary(g => g.Key, g => g.Select(x => x.ErrorMessage).ToArray());
                break;

            default:
                _logger.LogError(ex, "Unhandled exception on {Path}", context.Request.Path);
                problem.Status = (int)HttpStatusCode.InternalServerError;
                problem.Title = "Server Error";
                problem.Detail = "An unexpected error occurred. Please try again later.";
                break;
        }

        context.Response.StatusCode = problem.Status ?? 500;
        context.Response.ContentType = "application/problem+json";
        await context.Response.WriteAsync(JsonSerializer.Serialize(problem));
    }
}
