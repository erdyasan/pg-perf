using PgPerf.Configuration;
using PgPerf.Infrastructure;

namespace PgPerf.Benchmarking;

public class BenchmarkSuite
{
    private readonly QueryRunner _runner;
    private readonly IndexManager _indexManager;
    private readonly BenchOptions _options;

    public BenchmarkSuite(QueryRunner runner, IndexManager indexManager, BenchOptions options)
    {
        _runner = runner;
        _indexManager = indexManager;
        _options = options;
    }

    public async Task<List<BenchmarkResult>> RunAll()
    {
        var results = new List<BenchmarkResult>();

        foreach (IndexStrategy strategy in Enum.GetValues<IndexStrategy>())
        {
            Console.WriteLine($"\n--- Index Strategy: {strategy} ---");
            _indexManager.Apply(strategy);

            foreach (var approach in new[] { "A", "B", "C", "D", "E", "F" })
            {
                foreach (var pattern in _options.Patterns)
                {
                    var scenarioName = $"{strategy}";
                    var scenario = new BenchmarkScenario(scenarioName, strategy, approach, pattern);

                    Console.WriteLine($"  Scenario: {scenarioName}, Approach {approach}, Pattern: {pattern}");

                    // Warmup
                    for (int w = 0; w < _options.Warmup; w++)
                    {
                        await _runner.WarmupRun(scenario);
                    }

                    // Iterations
                    for (int i = 0; i < _options.Iterations; i++)
                    {
                        var result = await _runner.Run(scenario, i + 1);
                        results.Add(result);
                        Console.WriteLine($"    Run {i + 1}: {result.ExecutionTimeMs:F2} ms, {result.ActualRows} rows");
                    }
                }
            }
        }

        return results;
    }
}
