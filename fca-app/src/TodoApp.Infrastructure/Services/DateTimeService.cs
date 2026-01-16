using TodoApp.Application.Common.Interfaces;

namespace TodoApp.Infrastructure.Services;

public class DateTimeService : IDateTime
{
    public DateTime UtcNow => DateTime.UtcNow;
}
