namespace Mizan.SharedKernel;

/// <summary>Why an operation was refused. The API maps each value to one HTTP status code.</summary>
public enum ErrorType
{
    Validation,
    Unauthorized,
    NotFound,
    Conflict,
    BusinessRule,
}
