namespace TodoApp.IntegrationTests.Fixtures;

public record PaginatedListResponse<T>(
    IReadOnlyCollection<T> Items,
    int PageNumber,
    int TotalPages,
    int TotalCount,
    bool HasPreviousPage,
    bool HasNextPage);
