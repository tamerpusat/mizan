using Mizan.SharedKernel;

namespace Mizan.Risk.Domain.Cases;

internal static class CaseErrors
{
    public static readonly Error NotFound =
        Error.NotFound("Case.NotFound", "The case was not found.");

    public static readonly Error AlreadyDecided =
        Error.Conflict("Case.AlreadyDecided", "Somebody has already decided about this case.");
}
