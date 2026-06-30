namespace PgPerf.Benchmarking;

public record BenchmarkResult(
    string Scenario,
    string Approach,
    string Pattern,
    string GeneratedSql,
    string ExplainJson,
    double ExecutionTimeMs,
    double PlanningTimeMs,
    long SharedHitBlocks,
    long SharedReadBlocks,
    long ActualRows,
    int RunNumber
);
