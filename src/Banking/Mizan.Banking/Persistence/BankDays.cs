using System.Text.Json;
using Mizan.Banking.Domain.Statements;
using Mizan.Database;

namespace Mizan.Banking.Persistence;

internal sealed class BankDays(DbSession session) : IBankDays
{
    public async Task<BankDay> GetCurrentForUpdateAsync(CancellationToken cancellationToken)
    {
        var row = await session.QuerySingleAsync<BankDayRow>(
            Sql.Statements.GetCurrentForUpdate, new { }, cancellationToken);
        return BankDay.Restore(
            row.Day,
            row.EndsAt,
            JsonSerializer.Deserialize<Dictionary<string, long>>(row.LinesBefore)!,
            row.NextStepAt,
            row.RequestedAt);
    }

    public Task AddAsync(BankDay day, CancellationToken cancellationToken) => SaveAsync(Sql.Statements.InsertDay, day);

    public Task UpdateAsync(BankDay day, CancellationToken cancellationToken) => SaveAsync(Sql.Statements.UpdateDay, day);

    private Task SaveAsync(string sql, BankDay day)
    {
        session.Enqueue(
            sql,
            new BankDayRow(
                day.Day, day.EndsAt, JsonSerializer.Serialize(day.LinesBefore), day.NextStepAt, day.RequestedAt));
        return Task.CompletedTask;
    }

    private sealed record BankDayRow(
        DateOnly Day, DateTimeOffset EndsAt, string LinesBefore, DateTimeOffset? NextStepAt, DateTimeOffset? RequestedAt);
}
