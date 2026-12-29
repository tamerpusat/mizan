using Microsoft.Extensions.Options;
using Mizan.TestBank;
using Npgsql;

var builder = WebApplication.CreateBuilder(args);

builder.Services.Configure<BankOptions>(builder.Configuration.GetSection(BankOptions.Section));
builder.Services.AddSingleton(TimeProvider.System);
if (builder.Configuration.GetConnectionString("Journal") is { Length: > 0 } journal)
{
    builder.Services.AddSingleton(_ => NpgsqlDataSource.Create(journal));
    builder.Services.AddSingleton<IJournal, PostgresJournal>();
}
else
{
    builder.Services.AddSingleton<IJournal, NoJournal>();
}

builder.Services.AddSingleton<PendingReports>();
builder.Services.AddSingleton<Bank>();
builder.Services.AddSingleton(new HttpClient { Timeout = TimeSpan.FromSeconds(10) });
builder.Services.AddHostedService<Reporter>();

var app = builder.Build();

app.UseStaticFiles();

app.MapGet("/health/live", () => "alive");
app.MapGet("/health/ready", () => "ready");

app.MapBankApi();
app.MapPaymentPage();

await app.Services.GetRequiredService<Bank>().OpenAsync();
await app.RunAsync();
