using System.Text.Json;

namespace PgPerf.Benchmarking;

public static class ExplainParser
{
    public static (double ExecutionTimeMs, double PlanningTimeMs, long SharedHitBlocks, long SharedReadBlocks, long ActualRows) Parse(string explainJson)
    {
        double execTime = 0, planTime = 0;
        long hitBlocks = 0, readBlocks = 0, actualRows = 0;

        try
        {
            using var doc = JsonDocument.Parse(explainJson);
            var root = doc.RootElement;

            if (root.ValueKind == JsonValueKind.Array && root.GetArrayLength() > 0)
            {
                var first = root[0];

                // Top-level Planning Time
                if (first.TryGetProperty("Planning Time", out var pt))
                    planTime = pt.GetDouble();

                // Top-level Execution Time
                if (first.TryGetProperty("Execution Time", out var et))
                    execTime = et.GetDouble();

                // Traverse plan tree
                if (first.TryGetProperty("Plan", out var plan))
                    TraversePlan(plan, ref hitBlocks, ref readBlocks, ref actualRows);
            }
        }
        catch (JsonException)
        {
            // Return defaults if parse fails
        }

        return (execTime, planTime, hitBlocks, readBlocks, actualRows);
    }

    private static void TraversePlan(JsonElement plan, ref long hitBlocks, ref long readBlocks, ref long actualRows)
    {
        // Extract buffer stats
        if (plan.TryGetProperty("Shared Hit Blocks", out var hit))
            hitBlocks += hit.GetInt64();

        if (plan.TryGetProperty("Shared Read Blocks", out var read))
            readBlocks += read.GetInt64();

        // Extract actual rows
        if (plan.TryGetProperty("Actual Rows", out var rows))
            actualRows += rows.GetInt64();

        // Recursively traverse sub-plans
        if (plan.TryGetProperty("Plans", out var plans) && plans.ValueKind == JsonValueKind.Array)
        {
            foreach (var subPlan in plans.EnumerateArray())
            {
                TraversePlan(subPlan, ref hitBlocks, ref readBlocks, ref actualRows);
            }
        }
    }
}
