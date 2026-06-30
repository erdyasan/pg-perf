using System.Text.RegularExpressions;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using PgPerf.Domain;
using PgPerf.Infrastructure;

namespace PgPerf.Benchmarking;

public class QueryRunner
{
    private readonly PgPerfDbContext _context;

    public QueryRunner(PgPerfDbContext context)
    {
        _context = context;
    }

    private (IQueryable<Document> Query, string EfSql) BuildEfQuery(BenchmarkScenario scenario)
    {
        var pattern = scenario.Pattern;

        IQueryable<Document> query = scenario.Approach switch
        {
            // Approach A: CAST(LongColumn AS text) || ' ' || Description LIKE pattern
            "A" => _context.Documents
                .Where(d => EF.Functions.Like(
                    d.LongColumn.ToString() + " " + d.Description, pattern)),

            // Approach B: CAST(LongColumn AS text) LIKE pattern
            "B" => _context.Documents
                .Where(d => EF.Functions.Like(
                    d.LongColumn.ToString(), pattern)),

            // Approach C: TextColumn || ' ' || Description LIKE pattern (TextColumn concat, no CAST)
            "C" => _context.Documents
                .Where(d => EF.Functions.Like(
                    d.TextColumn + " " + d.Description, pattern)),

            // Approach D: TextColumn LIKE pattern (post-migration, single column)
            "D" => _context.Documents
                .Where(d => EF.Functions.Like(
                    d.TextColumn, pattern)),

            // Approach E: TextColumn OR Description (separate LIKEs)
            "E" => _context.Documents
                .Where(d => EF.Functions.Like(d.TextColumn, pattern)
                         || EF.Functions.Like(d.Description, pattern)),

            // Approach F: LongColumn.ToString() OR Description (CAST OR)
            "F" => _context.Documents
                .Where(d => EF.Functions.Like(d.LongColumn.ToString(), pattern)
                         || EF.Functions.Like(d.Description, pattern)),

            _ => throw new ArgumentOutOfRangeException(nameof(scenario.Approach),
                $"Unknown approach: {scenario.Approach}")
        };

        var efSql = query.ToQueryString();
        return (query, efSql);
    }

    /// <summary>
    /// Extract named parameter references (e.g. @__pattern_0) from EF Core generated SQL.
    /// </summary>
    private static List<string> ExtractParameterNames(string efSql)
    {
        var names = new List<string>();
        var matches = Regex.Matches(efSql, @"@\w+");
        foreach (Match match in matches)
        {
            if (!names.Contains(match.Value))
                names.Add(match.Value);
        }
        return names;
    }

    private async Task<string> ExecuteExplain(NpgsqlConnection conn, string efSql, string pattern)
    {
        var explainSql = $"EXPLAIN (ANALYZE, BUFFERS, FORMAT JSON) {efSql}";

        await using var cmd = conn.CreateCommand();
        cmd.CommandTimeout = 300;
        cmd.CommandText = explainSql;

        // EF Core generates named parameters like @__pattern_0 — extract and bind them
        var paramNames = ExtractParameterNames(efSql);
        foreach (var paramName in paramNames)
        {
            cmd.Parameters.Add(new NpgsqlParameter(paramName, pattern));
        }

        var result = await cmd.ExecuteScalarAsync();
        return result as string ?? "[]";
    }

    public async Task<BenchmarkResult> Run(BenchmarkScenario scenario, int runNumber)
    {
        var (query, efSql) = BuildEfQuery(scenario);

        var conn = (NpgsqlConnection)_context.Database.GetDbConnection();
        var wasClosed = conn.State == System.Data.ConnectionState.Closed;
        if (wasClosed) await conn.OpenAsync();

        string explainJson;
        try
        {
            explainJson = await ExecuteExplain(conn, efSql, scenario.Pattern);
        }
        finally
        {
            if (wasClosed) conn.Close();
        }

        var (execMs, planMs, hit, read, rows) = ExplainParser.Parse(explainJson);

        return new BenchmarkResult(
            scenario.Name,
            scenario.Approach,
            scenario.Pattern,
            efSql,
            explainJson,
            execMs,
            planMs,
            hit,
            read,
            rows,
            runNumber
        );
    }

    public async Task WarmupRun(BenchmarkScenario scenario)
    {
        var (query, efSql) = BuildEfQuery(scenario);
        await ExecuteExplainInner(efSql, scenario.Pattern);
    }

    private async Task ExecuteExplainInner(string efSql, string pattern)
    {
        var conn = (NpgsqlConnection)_context.Database.GetDbConnection();
        var wasClosed = conn.State == System.Data.ConnectionState.Closed;
        if (wasClosed) await conn.OpenAsync();

        try
        {
            var explainSql = $"EXPLAIN (ANALYZE, BUFFERS, FORMAT JSON) {efSql}";
            await using var cmd = conn.CreateCommand();
            cmd.CommandTimeout = 300;
            cmd.CommandText = explainSql;

            var paramNames = ExtractParameterNames(efSql);
            foreach (var paramName in paramNames)
            {
                cmd.Parameters.Add(new NpgsqlParameter(paramName, pattern));
            }

            await cmd.ExecuteNonQueryAsync();
        }
        finally
        {
            if (wasClosed) conn.Close();
        }
    }
}
