using PgPerf.Benchmarking;

namespace PgPerf.Reporting;

public class ResultReporter
{
    public void Print(List<BenchmarkResult> results)
    {
        Console.WriteLine();
        Console.WriteLine("=====================================================================================================");
        Console.WriteLine("| Scenario       | Appr | Pattern       | Exec(ms) | Plan(ms) | Hit     | Read    | Rows    |");
        Console.WriteLine("=====================================================================================================");

        // Group and average (drop best/worst of 5)
        var grouped = results
            .GroupBy(r => (r.Scenario, r.Approach, r.Pattern))
            .OrderBy(g => g.Key.Scenario)
            .ThenBy(g => g.Key.Approach)
            .ThenBy(g => g.Key.Pattern);

        foreach (var group in grouped)
        {
            var sorted = group.OrderBy(r => r.ExecutionTimeMs).ToList();
            var middle = sorted.Skip(1).Take(sorted.Count - 2).ToList();
            var avgExec = middle.Any() ? middle.Average(r => r.ExecutionTimeMs) : sorted.Average(r => r.ExecutionTimeMs);
            var avgPlan = middle.Any() ? middle.Average(r => r.PlanningTimeMs) : sorted.Average(r => r.PlanningTimeMs);
            var avgHit = (long)(middle.Any() ? middle.Average(r => r.SharedHitBlocks) : sorted.Average(r => r.SharedHitBlocks));
            var avgRead = (long)(middle.Any() ? middle.Average(r => r.SharedReadBlocks) : sorted.Average(r => r.SharedReadBlocks));
            var avgRows = (long)(middle.Any() ? middle.Average(r => r.ActualRows) : sorted.Average(r => r.ActualRows));

            Console.WriteLine(
                $"| {group.Key.Scenario,-15} | {group.Key.Approach,-4} | {group.Key.Pattern,-13} | {avgExec,8:F2} | {avgPlan,7:F2} | {avgHit,7} | {avgRead,7} | {avgRows,7} |");
        }

        Console.WriteLine("=====================================================================================================");
        Console.WriteLine();
    }
}
