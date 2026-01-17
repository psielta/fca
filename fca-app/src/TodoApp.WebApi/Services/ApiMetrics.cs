using System.Diagnostics.Metrics;

namespace TodoApp.WebApi.Services;

public class ApiMetrics
{
    private readonly Counter<long> _todosCreated;
    private readonly Counter<long> _todosCompleted;
    private readonly Counter<long> _usersRegistered;
    private readonly Histogram<double> _requestDuration;

    public ApiMetrics(IMeterFactory meterFactory)
    {
        var meter = meterFactory.Create("TodoApp.Api");

        _todosCreated = meter.CreateCounter<long>(
            "todoapp.todos.created",
            unit: "items",
            description: "Number of todos created");

        _todosCompleted = meter.CreateCounter<long>(
            "todoapp.todos.completed",
            unit: "items",
            description: "Number of todos completed");

        _usersRegistered = meter.CreateCounter<long>(
            "todoapp.users.registered",
            unit: "users",
            description: "Number of users registered");

        _requestDuration = meter.CreateHistogram<double>(
            "todoapp.request.duration",
            unit: "ms",
            description: "Duration of HTTP requests");
    }

    public void TodoCreated() => _todosCreated.Add(1);
    public void TodoCompleted() => _todosCompleted.Add(1);
    public void UserRegistered() => _usersRegistered.Add(1);
    public void RecordRequestDuration(double durationMs) => _requestDuration.Record(durationMs);
}
