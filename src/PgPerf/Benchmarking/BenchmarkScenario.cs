using PgPerf.Infrastructure;

namespace PgPerf.Benchmarking;

public record BenchmarkScenario(string Name, IndexStrategy Strategy, string Approach, string Pattern);
