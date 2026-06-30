namespace PgPerf.Domain;

public class Document
{
    public int Id { get; set; }
    public long LongColumn { get; set; }
    public string TextColumn { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
}
