using Mizan.Database;
using Mizan.Hosting;
using Mizan.Messaging;
using Mizan.Risk;
using Mizan.Risk.Api;
using Mizan.Risk.Persistence;
using Mizan.UseCases;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults("risk");
builder.Services
    .AddUseCases(typeof(Program).Assembly)
    .AddRules()
    .AddPersistence(builder.Configuration.GetDatabaseConnectionString())
    .AddMessaging("risk", builder.Configuration.GetBrokerConnectionString())
    .AddOutbox()
    .AddInbox(typeof(Program).Assembly);

var app = builder.Build();

await app.MigrateDatabaseAsync();

app.UseServiceDefaults();
app.MapCases();

await app.RunAsync();
