namespace TodoApp.Application.Common.Interfaces;

public interface ICorrelationContext
{
    string? CorrelationId { get; }
}
