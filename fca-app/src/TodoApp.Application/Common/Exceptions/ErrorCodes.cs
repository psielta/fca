namespace TodoApp.Application.Common.Exceptions;

/// <summary>
/// Standardized error codes for programmatic error handling by API clients.
/// Format: CATEGORY-XXX
/// </summary>
public static class ErrorCodes
{
    // Validation (VAL-XXX)
    public const string ValidationFailed = "VAL-001";
    public const string InvalidInput = "VAL-002";

    // Authentication (AUTH-XXX)
    public const string InvalidCredentials = "AUTH-001";
    public const string TokenExpired = "AUTH-002";
    public const string Unauthorized = "AUTH-003";

    // Authorization (AUTHZ-XXX)
    public const string Forbidden = "AUTHZ-001";
    public const string InsufficientPermissions = "AUTHZ-002";

    // Resources (RES-XXX)
    public const string NotFound = "RES-001";
    public const string Conflict = "RES-002";
    public const string AlreadyExists = "RES-003";
    public const string InvalidReference = "RES-004";

    // Domain (DOM-XXX)
    public const string DomainRuleViolation = "DOM-001";
    public const string InvalidOperation = "DOM-002";

    // System (SYS-XXX)
    public const string InternalError = "SYS-001";
    public const string ServiceUnavailable = "SYS-002";
}
