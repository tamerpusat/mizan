using Mizan.Database;
using Mizan.Hosting;
using Mizan.Ledger.Api.Endpoints;
using Mizan.Ledger.Api.Startup;
using Mizan.Ledger.Application;
using Mizan.Ledger.Infrastructure;
using Mizan.Ledger.Persistence;
using Mizan.Messaging;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults("ledger");
builder.Services
    .AddApplication()
    .AddPersistence(builder.Configuration.GetDatabaseConnectionString())
    .AddInfrastructure(builder.Configuration.GetBrokerConnectionString())
    .AddScoped<OperatorSeeder>();

var app = builder.Build();

await app.MigrateDatabaseAsync();
await app.SeedOperatorAsync();

app.UseServiceDefaults();
app.MapDiscovery();
app.MapApi();

await app.RunAsync();
