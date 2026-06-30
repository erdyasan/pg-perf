using System.Text;
using PgPerf.Benchmarking;

namespace PgPerf.Reporting;

public class MarkdownWriter
{
    public void Write(List<BenchmarkResult> results)
    {
        var timestamp = DateTime.Now.ToString("yyyyMMdd-HHmmss");
        var dir = Path.Combine("results");
        var filePath = Path.Combine(dir, $"benchmark-{timestamp}.md");
        var plansDir = Path.Combine(dir, "plans");

        Directory.CreateDirectory(dir);
        Directory.CreateDirectory(plansDir);

        var sb = new StringBuilder();

        sb.AppendLine("# PostgreSQL Performance Benchmark Results");
        sb.AppendLine();
        sb.AppendLine("## Environment");
        sb.AppendLine($"- PostgreSQL: version (run `SHOW server_version`)");
        sb.AppendLine($"- Row count: 2,000,000");
        sb.AppendLine($"- Table size: (run `pg_size_pretty(pg_total_relation_size('documents'))`)");
        sb.AppendLine();

        // Generated SQL samples
        var sampleA = results.FirstOrDefault(r => r.Approach == "A");
        var sampleB = results.FirstOrDefault(r => r.Approach == "B");
        var sampleC = results.FirstOrDefault(r => r.Approach == "C");
        var sampleD = results.FirstOrDefault(r => r.Approach == "D");
        var sampleE = results.FirstOrDefault(r => r.Approach == "E");
        var sampleF = results.FirstOrDefault(r => r.Approach == "F");

        sb.AppendLine("## Generated SQL");
        sb.AppendLine();
        sb.AppendLine("### Approach A (CAST LongColumn AS text) || ' ' || Description LIKE pattern");
        sb.AppendLine("```sql");
        sb.AppendLine(sampleA?.GeneratedSql ?? "N/A");
        sb.AppendLine("```");
        sb.AppendLine();

        sb.AppendLine("### Approach B (CAST LongColumn AS text) LIKE pattern");
        sb.AppendLine("```sql");
        sb.AppendLine(sampleB?.GeneratedSql ?? "N/A");
        sb.AppendLine("```");
        sb.AppendLine();

        sb.AppendLine("### Approach C (TextColumn || Description LIKE pattern — no CAST concat)");
        sb.AppendLine("```sql");
        sb.AppendLine(sampleC?.GeneratedSql ?? "N/A");
        sb.AppendLine("```");
        sb.AppendLine();

        sb.AppendLine("### Approach D (TextColumn LIKE pattern — post-migration, single column)");
        sb.AppendLine("```sql");
        sb.AppendLine(sampleD?.GeneratedSql ?? "N/A");
        sb.AppendLine("```");
        sb.AppendLine();

        sb.AppendLine("### Approach E (TextColumn OR Description — separate LIKEs)");
        sb.AppendLine("```sql");
        sb.AppendLine(sampleE?.GeneratedSql ?? "N/A");
        sb.AppendLine("```");
        sb.AppendLine();

        sb.AppendLine("### Approach F (LongColumn CAST text OR Description — CAST OR)");
        sb.AppendLine("```sql");
        sb.AppendLine(sampleF?.GeneratedSql ?? "N/A");
        sb.AppendLine("```");
        sb.AppendLine();

        // Results table
        sb.AppendLine("## Results");
        sb.AppendLine();
        sb.AppendLine("| Scenario | Approach | Pattern | Exec (ms) | Plan (ms) | Hit Blocks | Read Blocks | Rows |");
        sb.AppendLine("|---|---|---|---|---|---|---|---|");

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

            sb.AppendLine($"| {group.Key.Scenario} | {group.Key.Approach} | {group.Key.Pattern} | {avgExec:F2} | {avgPlan:F2} | {avgHit} | {avgRead} | {avgRows} |");
        }

        sb.AppendLine();

        // EXPLAIN plans
        sb.AppendLine("## EXPLAIN Plans");
        sb.AppendLine();

        foreach (var group in grouped)
        {
            var firstRun = group.First();
            var fileName = $"{group.Key.Scenario}-{group.Key.Approach}-{SanitizeFileName(group.Key.Pattern)}";
            var planPath = Path.Combine(plansDir, $"{fileName}.txt");

            sb.AppendLine($"### {group.Key.Scenario} / {group.Key.Approach} / {group.Key.Pattern}");
            sb.AppendLine("```json");
            sb.AppendLine(firstRun.ExplainJson);
            sb.AppendLine("```");
            sb.AppendLine();

            // Save individual plan to file
            File.WriteAllText(planPath, firstRun.ExplainJson);
        }

        // Auto-generated findings
        sb.AppendLine("## Findings");
        sb.AppendLine();
        sb.AppendLine(AnalyzeResults(results));

        File.WriteAllText(filePath, sb.ToString());
        Console.WriteLine($"Report written to {filePath}");
    }

    private static string SanitizeFileName(string pattern)
    {
        return pattern.Replace("%", "").Replace("/", "_").Replace("\\", "_");
    }

    private static string AnalyzeResults(List<BenchmarkResult> results)
    {
        var findings = new List<string>();

        // Compare approach A vs B vs C vs D
        var grouped = results
            .GroupBy(r => (r.Scenario, r.Approach, r.Pattern))
            .Select(g =>
            {
                var sorted = g.OrderBy(r => r.ExecutionTimeMs).ToList();
                var middle = sorted.Skip(1).Take(sorted.Count - 2).ToList();
                var avgExec = middle.Any() ? middle.Average(r => r.ExecutionTimeMs) : sorted.Average(r => r.ExecutionTimeMs);
                return new { g.Key.Scenario, g.Key.Approach, g.Key.Pattern, AvgExec = avgExec };
            })
            .ToList();

        var approaches = new[] { "A", "B", "C", "D", "E", "F" };
        var patterns = new[] { "%ankara%", "%de%", "%xyzqwerty%" };
        var strategies = new[] { "None", "BTree", "GinTrigram" };

        // Approach comparison (same strategy, same pattern) — compare all against D (single TextColumn baseline)
        foreach (var strategy in strategies)
        {
            foreach (var pattern in patterns)
            {
                var dVal = grouped.FirstOrDefault(g => g.Scenario == strategy && g.Approach == "D" && g.Pattern == pattern);
                foreach (var other in new[] { "A", "B", "C", "E", "F" })
                {
                    var oVal = grouped.FirstOrDefault(g => g.Scenario == strategy && g.Approach == other && g.Pattern == pattern);
                    if (dVal != null && oVal != null && dVal.AvgExec > 0)
                    {
                        var diff = oVal.AvgExec - dVal.AvgExec;
                        var pct = (diff / dVal.AvgExec) * 100;
                        findings.Add($"- **{strategy} / {pattern}**: Approach {other} is {diff:F2}ms ({pct:F1}%) {(diff > 0 ? "slower" : "faster")} than Approach D (single TextColumn baseline).");
                    }
                }
            }
        }

        // Strategy comparison (same approach, same pattern)
        foreach (var approach in approaches)
        {
            foreach (var pattern in patterns)
            {
                var none = grouped.FirstOrDefault(g => g.Scenario == "None" && g.Approach == approach && g.Pattern == pattern);
                var gin = grouped.FirstOrDefault(g => g.Scenario == "GinTrigram" && g.Approach == approach && g.Pattern == pattern);
                if (none != null && gin != null && none.AvgExec > 0)
                {
                    var speedup = ((none.AvgExec - gin.AvgExec) / none.AvgExec) * 100;
                    findings.Add($"- **Approach {approach} / {pattern}**: GinTrigram is {speedup:F1}% {(speedup > 0 ? "faster" : "slower")} than No Index.");
                }
            }
        }

        if (findings.Count == 0)
        {
            findings.Add("- Insufficient data for analysis.");
        }

        return string.Join("\n", findings);
    }
}
