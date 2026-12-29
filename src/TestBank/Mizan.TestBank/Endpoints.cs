using Microsoft.Extensions.Options;

namespace Mizan.TestBank;

public static class Endpoints
{
    /// <summary>For the computers of those who have an account here.</summary>
    public static void MapBankApi(this IEndpointRouteBuilder app)
    {
        var api = app.MapGroup("/v1").AddEndpointFilter(async (context, next) =>
        {
            var options = context.HttpContext.RequestServices.GetRequiredService<IOptions<BankOptions>>();
            return context.HttpContext.Request.Headers.Authorization == $"Bearer {options.Value.ApiKey}"
                ? await next(context)
                : Results.Unauthorized();
        });

        api.MapPost("/transfers", async (TransferOrder order, HttpContext context, Bank bank) =>
        {
            var habit = Habits.Of(order.Iban);
            if (habit == Habit.ChecksName)
            {
                return Results.UnprocessableEntity(new Transfer(order.Reference, "rejected", "BE01"));
            }

            var (transfer, isNew) = await bank.OrderAsync(order);
            if (isNew && habit == Habit.LosesAnswer)
            {
                context.Abort();
                return Results.Empty;
            }

            return isNew ? Results.Json(transfer, statusCode: StatusCodes.Status201Created) : Results.Ok(transfer);
        });

        api.MapGet("/payments/{reference:guid}", async (Guid reference, Bank bank) =>
            await bank.FindPaymentAsync(reference) is { } payment ? Results.Ok(payment) : Results.NotFound());

        api.MapGet("/statements/{day}", async (DateOnly day, Bank bank, TimeProvider clock) =>
        {
            // Before looking into the books. Otherwise something could be missing that was written down in the meantime.
            var now = clock.GetUtcNow();
            return Statement.Of(day, await bank.GetMovementsAsync(), now) is { } statement
                ? Results.Text($"{statement.Declaration}{statement}", "application/xml")
                : Results.NotFound();
        });
    }

    /// <summary>For people. What they have to pay stands in the link, and nobody but the recipient can have made it.</summary>
    public static void MapPaymentPage(this IEndpointRouteBuilder app)
    {
        app.MapGet("/pay", (HttpRequest request, IOptions<BankOptions> options, TimeProvider clock) =>
            Read(request, options, clock) is { } payment
                ? Html(PaymentPage.For(payment, request.Query["lang"]))
                : Html(PaymentPage.ForInvalidLink(request.Query["lang"]), StatusCodes.Status400BadRequest));

        app.MapPost("/pay", async (HttpRequest request, IOptions<BankOptions> options, TimeProvider clock, Bank bank) =>
        {
            if (Read(request, options, clock) is not { } payment)
            {
                return Html(PaymentPage.ForInvalidLink(request.Query["lang"]), StatusCodes.Status400BadRequest);
            }

            var form = await request.ReadFormAsync();
            var habit = Enum.TryParse<Habit>(form["habit"], out var chosen) ? chosen : Habit.Reliable;
            var failure = form["decision"] != "pay" ? "DS02" : habit == Habit.Closed ? "AM04" : null;
            await bank.SettleAsync(payment, failure, habit);

            // The browser asks for the next page with GET, so reloading that one does not pay again.
            return Results.Redirect(payment.Return, permanent: false, preserveMethod: false);
        });
    }

    private static PaymentRequest? Read(HttpRequest request, IOptions<BankOptions> options, TimeProvider clock) =>
        PaymentRequest.Read(request.QueryString.Value, options.Value.Secret) is { } payment
        && payment.Expires > clock.GetUtcNow()
            ? payment
            : null;

    private static IResult Html(string page, int status = StatusCodes.Status200OK) =>
        Results.Content(page, "text/html; charset=utf-8", statusCode: status);
}
