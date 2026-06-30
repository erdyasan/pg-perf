namespace PgPerf.Configuration;

public class BenchOptions
{
    public int RowCount { get; set; } = 2_000_000;
    public int Iterations { get; set; } = 5;
    public int Warmup { get; set; } = 2;
    public string[] Patterns { get; set; } = ["%ankara%", "%de%", "%xyzqwerty%"];
}
