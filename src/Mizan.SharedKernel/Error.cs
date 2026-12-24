namespace Mizan.SharedKernel;

/// <param name="Code">Stable, machine-readable identifier. Clients use it to show the text in the user's language.</param>
/// <param name="Message">The same in English. Safe to show, for clients that have no text of their own.</param>
public record Error(string Code, string Message, ErrorType Type)
{
    public static Error Validation(string code, string message) => new(code, message, ErrorType.Validation);

    public static Error Unauthorized(string code, string message) => new(code, message, ErrorType.Unauthorized);

    public static Error NotFound(string code, string message) => new(code, message, ErrorType.NotFound);

    public static Error Conflict(string code, string message) => new(code, message, ErrorType.Conflict);

    public static Error BusinessRule(string code, string message) => new(code, message, ErrorType.BusinessRule);
}
