using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Configuration;
using PgPerf.Configuration;
using PgPerf.Infrastructure;
using PgPerf.Benchmarking;
using PgPerf.Reporting;

var builder = Host.CreateApplicationBuilder(args);

builder.Configuration.AddJsonFile("appsettings.json", optional: false);

builder.Services.Configure<BenchOptions>(builder.Configuration.GetSection("BenchOptions"));

// Register BenchOptions as a concrete instance for direct DI
builder.Services.AddSingleton(sp =>
{
    var config = sp.GetRequiredService<IConfiguration>();
    var opts = new BenchOptions();
    config.GetSection("BenchOptions").Bind(opts);
    return opts;
});

builder.Services.AddSingleton<PgPerfDbContext>();
builder.Services.AddSingleton<IndexManager>();
builder.Services.AddSingleton<DbSeeder>();
builder.Services.AddSingleton<QueryRunner>();
builder.Services.AddSingleton<BenchmarkSuite>();
builder.Services.AddSingleton<ResultReporter>();
builder.Services.AddSingleton<MarkdownWriter>();

var host = builder.Build();

try
{
    // --- PHASE 1: Seed (skip if data already exists) ---
    var dbContext = host.Services.GetRequiredService<PgPerfDbContext>();
    var hasData = await dbContext.Documents.AnyAsync();
    if (!hasData)
    {
        Console.WriteLine("=== SEEDING ===");
        var seeder = host.Services.GetRequiredService<DbSeeder>();
        await seeder.Seed();
    }
    else
    {
        Console.WriteLine($"=== SKIP SEEDING (table already has data) ===");
    }

    // --- PHASE 2: Benchmark ---
    Console.WriteLine("=== BENCHMARKING ===");
    var suite = host.Services.GetRequiredService<BenchmarkSuite>();
    var results = await suite.RunAll();

    // --- PHASE 3: Report ---
    Console.WriteLine("=== RESULTS ===");
    var reporter = host.Services.GetRequiredService<ResultReporter>();
    reporter.Print(results);

    var writer = host.Services.GetRequiredService<MarkdownWriter>();
    writer.Write(results);
}
catch (Exception ex)
{
    Console.Error.WriteLine($"FATAL ERROR: {ex.GetType().Name}: {ex.Message}");
    Console.Error.WriteLine(ex.StackTrace);
    return 1;
}

return 0;
