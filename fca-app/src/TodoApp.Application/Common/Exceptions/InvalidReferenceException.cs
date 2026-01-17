namespace TodoApp.Application.Common.Exceptions;

/// <summary>
/// Exception thrown when a referenced entity in a request body does not exist.
/// This results in HTTP 422 Unprocessable Entity, distinguishing it from
/// NotFoundException which is used for resource lookups by URL path (404).
/// </summary>
public class InvalidReferenceException : Exception
{
    public InvalidReferenceException(string entityName, object key)
        : base($"Referenced entity \"{entityName}\" ({key}) was not found.")
    {
        EntityName = entityName;
        Key = key;
    }

    public string EntityName { get; }
    public object Key { get; }
}
