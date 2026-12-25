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

app.UseStaticFiles();

app.MapGet("/health/live", () => "alive");
app.MapGet("/health/ready", () => "ready");

app.MapBankApi();
app.MapPaymentPage();

await app.RunAsync();
