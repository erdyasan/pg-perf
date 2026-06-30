using Microsoft.EntityFrameworkCore;

namespace PgPerf.Infrastructure;

public enum IndexStrategy
{
    None,
    BTree,
    GinTrigram
}

public class IndexManager
{
    private readonly PgPerfDbContext _context;

    public IndexManager(PgPerfDbContext context)
    {
        _context = context;
    }

    public void Apply(IndexStrategy strategy)
    {
        var conn = _context.Database.GetDbConnection();
        var wasClosed = conn.State == System.Data.ConnectionState.Closed;
        if (wasClosed) conn.Open();

        using var cmd = conn.CreateCommand();
        cmd.CommandTimeout = 300; // 5 minutes for index creation

        // Drop all non-PK indexes
        cmd.CommandText = """
            DROP INDEX IF EXISTS ix_text_btree;
            DROP INDEX IF EXISTS ix_desc_btree;
            DROP INDEX IF EXISTS ix_text_gin;
            DROP INDEX IF EXISTS ix_desc_gin;
            DROP INDEX IF EXISTS ix_concat_gin;
            """;
        cmd.ExecuteNonQuery();

        switch (strategy)
        {
            case IndexStrategy.None:
                break;

            case IndexStrategy.BTree:
                cmd.CommandText = "CREATE INDEX ix_text_btree ON documents (\"TextColumn\");";
                cmd.ExecuteNonQuery();
                cmd.CommandText = "CREATE INDEX ix_desc_btree ON documents (\"Description\");";
                cmd.ExecuteNonQuery();
                break;

            case IndexStrategy.GinTrigram:
                cmd.CommandText = "CREATE EXTENSION IF NOT EXISTS pg_trgm;";
                cmd.ExecuteNonQuery();
                cmd.CommandText = "CREATE INDEX ix_text_gin ON documents USING gin (\"TextColumn\" gin_trgm_ops);";
                cmd.ExecuteNonQuery();
                cmd.CommandText = "CREATE INDEX ix_desc_gin ON documents USING gin (\"Description\" gin_trgm_ops);";
                cmd.ExecuteNonQuery();
                break;
        }

        cmd.CommandText = "ANALYZE documents;";
        cmd.ExecuteNonQuery();

        if (wasClosed) conn.Close();
    }
}
