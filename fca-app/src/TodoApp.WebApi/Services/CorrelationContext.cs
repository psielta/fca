using TodoApp.Application.Common.Interfaces;

namespace TodoApp.WebApi.Services;

public class CorrelationContext(IHttpContextAccessor httpContextAccessor) : ICorrelationContext
{
    public string? CorrelationId =>
        httpContextAccessor.HttpContext?.Items["CorrelationId"] as string;
}
