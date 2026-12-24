namespace Mizan.SharedKernel;

/// <summary>What is wrong with one field. Code and message mean the same as in <see cref="Error"/>.</summary>
public sealed record FieldError(string Field, string Code, string Message);

/// <summary>The input itself is malformed; carries the reasons for each offending field.</summary>
public sealed record ValidationError(IReadOnlyList<FieldError> Fields)
    : Error("Validation.Failed", "One or more fields are invalid.", ErrorType.Validation);
