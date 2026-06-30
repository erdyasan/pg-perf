using Microsoft.EntityFrameworkCore;
using Npgsql;
using PgPerf.Configuration;
using PgPerf.Data;

namespace PgPerf.Infrastructure;

public class DbSeeder
{
    private readonly PgPerfDbContext _context;
    private readonly BenchOptions _options;

    public DbSeeder(PgPerfDbContext context, BenchOptions options)
    {
        _context = context;
        _options = options;
    }

    public async Task Seed()
    {
        Console.WriteLine($"Dropping and recreating database...");

        await _context.Database.EnsureDeletedAsync();
        await _context.Database.EnsureCreatedAsync();

        var conn = (NpgsqlConnection)_context.Database.GetDbConnection();
        if (conn.State == System.Data.ConnectionState.Closed)
            await conn.OpenAsync();

        var rng = new Random(42);
        var totalRows = _options.RowCount;
        var batchSize = 50_000;
        var sw = System.Diagnostics.Stopwatch.StartNew();

        Console.WriteLine($"Inserting {totalRows:N0} rows in batches of {batchSize:N0}...");

        for (int offset = 0; offset < totalRows; offset += batchSize)
        {
            var count = Math.Min(batchSize, totalRows - offset);

            await using var writer = conn.BeginBinaryImport(
                "COPY documents (\"LongColumn\", \"TextColumn\", \"Description\") FROM STDIN (FORMAT BINARY)");

            for (int i = 0; i < count; i++)
            {
                var rowIdx = offset + i;
                long longColumn;
                string textColumn;
                string description;

                longColumn = rng.NextInt64(1000000000, 9999999999);

                // ~5% of rows: TextColumn contains "ankara"
                if (rng.NextDouble() < 0.05)
                {
                    textColumn = longColumn.ToString() + " " + TurkishTextSource.GenerateParagraph(rng, targetWord: "ankara");
                }
                else
                {
                    textColumn = longColumn.ToString() + " " + TurkishTextSource.GenerateParagraph(rng);
                }

                // ~30% of rows: Description contains "de" naturally through suffix variants
                if (rng.NextDouble() < 0.30)
                {
                    description = TurkishTextSource.GenerateParagraph(rng, targetWord: "de");
                }
                else
                {
                    description = TurkishTextSource.GenerateParagraph(rng);
                }

                writer.StartRow();
                writer.Write(longColumn, NpgsqlTypes.NpgsqlDbType.Bigint);
                writer.Write(textColumn, NpgsqlTypes.NpgsqlDbType.Text);
                writer.Write(description, NpgsqlTypes.NpgsqlDbType.Text);
            }

            await writer.CompleteAsync();

            if ((offset + count) % 200_000 == 0 || (offset + count) == totalRows)
            {
                Console.WriteLine($"  {offset + count:N0} rows inserted...");
            }
        }

        sw.Stop();
        Console.WriteLine($"Insert completed in {sw.Elapsed.TotalSeconds:F2}s");

        // Vacuum and analyze
        Console.WriteLine("Running VACUUM ANALYZE...");
        var vacuumSw = System.Diagnostics.Stopwatch.StartNew();

        await using (var cmd = conn.CreateCommand())
        {
            cmd.CommandText = "VACUUM ANALYZE documents;";
            cmd.CommandTimeout = 300;
            await cmd.ExecuteNonQueryAsync();
        }

        vacuumSw.Stop();
        Console.WriteLine($"VACUUM ANALYZE completed in {vacuumSw.Elapsed.TotalSeconds:F2}s");
    }
}
