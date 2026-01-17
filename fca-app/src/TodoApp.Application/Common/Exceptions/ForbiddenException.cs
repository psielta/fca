namespace TodoApp.Application.Common.Exceptions;

public class ForbiddenException : Exception
{
    public string ErrorCode { get; }

    public ForbiddenException(string message, string errorCode = ErrorCodes.Forbidden)
        : base(message)
    {
        ErrorCode = errorCode;
    }

    public ForbiddenException(string message, Exception innerException, string errorCode = ErrorCodes.Forbidden)
        : base(message, innerException)
    {
        ErrorCode = errorCode;
    }
}
