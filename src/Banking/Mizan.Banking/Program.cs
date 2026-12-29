using Mizan.Banking.Api;
using Mizan.Banking.Infrastructure;
using Mizan.Banking.Persistence;
using Mizan.Database;
using Mizan.Hosting;
using Mizan.Messaging;
using Mizan.UseCases;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults("banking");
builder.Services
    .AddUseCases(typeof(Program).Assembly)
    .AddPersistence(builder.Configuration.GetDatabaseConnectionString())
    .AddInfrastructure()
    .AddMessaging("banking", builder.Configuration.GetBrokerConnectionString())
    .AddOutbox()
    .AddInbox(typeof(Program).Assembly);

var app = builder.Build();

await app.MigrateDatabaseAsync();

app.UseServiceDefaults();
app.MapTopUps();
app.MapStatements();
app.MapBankWebhook();

await app.RunAsync();
