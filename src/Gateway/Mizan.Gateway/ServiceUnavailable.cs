using Yarp.ReverseProxy.Forwarder;

namespace Mizan.Gateway;

/// <summary>
/// One service that is down is not the end of all others. Whoever asked for something of this one gets an
/// answer in the same form as every other refusal, with a code that a client can translate.
/// </summary>
internal static class ServiceUnavailable
{
    public const string Code = "Service.Unavailable";

    public static void Explain(ProblemDetailsContext context)
    {
        if (context.HttpContext.GetForwarderErrorFeature() is null)
        {
            return;
        }

        context.ProblemDetails.Detail = "The service behind this address does not answer. Try again a little later.";
        context.ProblemDetails.Extensions["code"] = Code;
    }
}
