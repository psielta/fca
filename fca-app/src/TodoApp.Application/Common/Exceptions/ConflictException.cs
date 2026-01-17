namespace TodoApp.Application.Common.Exceptions;

public class ConflictException : Exception
{
    public string ErrorCode { get; }

    public ConflictException(string message, string errorCode = ErrorCodes.Conflict)
        : base(message)
    {
        ErrorCode = errorCode;
    }

    public ConflictException(string message, Exception innerException, string errorCode = ErrorCodes.Conflict)
        : base(message, innerException)
    {
        ErrorCode = errorCode;
    }
}
