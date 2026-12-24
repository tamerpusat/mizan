using Mizan.Database;
using Mizan.Hosting;
using Mizan.Messaging;
using Mizan.Notifications.Api;
using Mizan.Notifications.Persistence;
using Mizan.UseCases;

var builder = WebApplication.CreateBuilder(args);

builder.AddServiceDefaults("notifications");
builder.Services
    .AddUseCases(typeof(Program).Assembly)
    .AddPersistence(builder.Configuration.GetDatabaseConnectionString())
    .AddMessaging("notifications", builder.Configuration.GetBrokerConnectionString())
    .AddInbox(typeof(Program).Assembly);

var app = builder.Build();

await app.MigrateDatabaseAsync();

app.UseServiceDefaults();
app.MapNotifications();

await app.RunAsync();
