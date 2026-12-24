using System.Data;
using Dapper;

namespace Mizan.Persistence;

internal static class DapperConfiguration
{
    public static void Apply()
    {
        // Lets the column "owner_id" fill the parameter "OwnerId".
        DefaultTypeMap.MatchNamesWithUnderscores = true;
        SqlMapper.AddTypeHandler(new DateTimeOffsetHandler());
    }

    /// <summary>PostgreSQL returns timestamptz as a UTC DateTime. The rest of the code uses DateTimeOffset.</summary>
    private sealed class DateTimeOffsetHandler : SqlMapper.TypeHandler<DateTimeOffset>
    {
        public override DateTimeOffset Parse(object value) => new((DateTime)value, TimeSpan.Zero);

        public override void SetValue(IDbDataParameter parameter, DateTimeOffset value) =>
            parameter.Value = value.ToUniversalTime();
    }
}
