using Microsoft.Extensions.Options;
using Mizan.TestBank;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<BankOptions>(builder.Configuration.GetSection(BankOptions.Section));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<PendingReports>();
builder.Services.AddSingleton<Bank>();
builder.Services.AddSingleton(new HttpClient { Timeout = TimeSpan.FromSeconds(10) });
builder.Services.AddHostedService<Reporter>();

var app = builder.Build();

app.MapGet("/health/live", () => "alive");

app.MapPost("/v1/transfers", (TransferOrder order, HttpContext context, Bank bank, IOptions<BankOptions> options) =>
{
    if (context.Request.Headers.Authorization != $"Bearer {options.Value.ApiKey}")
    {
        return Results.Unauthorized();
    }

    var habit = Habits.Of(order.Iban);
    if (habit == Habit.ChecksName)
    {
        return Results.UnprocessableEntity(new Transfer(order.Reference, "rejected", "BE01"));
    }

    var (transfer, isNew) = bank.Order(order);
    if (isNew && habit == Habit.LosesAnswer)
    {
        context.Abort();
        return Results.Empty;
    }

    return isNew ? Results.Json(transfer, statusCode: StatusCodes.Status201Created) : Results.Ok(transfer);
});

await app.RunAsync();
