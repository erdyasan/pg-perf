# pg-perf — PostgreSQL LIKE Performance Benchmark

2 milyon satırlık bir benchmark ile PostgreSQL'de farklı LIKE yaklaşımlarının performansını karşılaştırır. CAST + concat, CAST tek sütun, text concat, text tek sütun, text OR ve CAST OR senaryolarını B-tree ve GIN trigram index stratejileriyle test eder.

## Prerequisites

- [.NET 8 SDK](https://dotnet.microsoft.com/download/dotnet/8.0) or later
- [Docker](https://www.docker.com/)

## Quick Start

```bash
# 1. Start PostgreSQL 16 (port 5433, pg_trgm extension auto-installed)
docker compose up -d

# 2. Wait for PostgreSQL to be ready (optional — dotnet run will retry)
docker compose logs postgres | grep "ready to accept connections"

# 3. Run (seed 2M rows → benchmark 6 approaches × 3 strategies × 3 patterns → report)
dotnet run --project src/PgPerf --configuration Release
```

First run seeds the database (~5-10 min). Subsequent runs skip seeding and only run benchmarks.

## Output

- Console: summary table with execution times, buffer hits/reads, row counts
- Markdown: `results/benchmark-*.md` — full report with generated SQL, EXPLAIN ANALYZE plans, auto-generated findings

## Approaches Tested

| # | Approach | SQL |
|---|---|---|
| A | CAST + concat | `LongColumn::text \|\| ' ' \|\| Description LIKE` |
| B | CAST single | `LongColumn::text LIKE` |
| C | TextConcat | `TextColumn \|\| ' ' \|\| Description LIKE` |
| D | TextSingle | `TextColumn LIKE` |
| E | Text OR | `TextColumn LIKE OR Description LIKE` |
| F | CAST OR | `LongColumn::text LIKE OR Description LIKE` |

## Index Strategies

- None (baseline)
- B-tree (useless for `LIKE '%x%'` — leading wildcard)
- GIN trigram (`pg_trgm` extension)

## Blog Post

Detaylı analiz ve sonuçlar: [PostgreSQL LIKE Performansı](https://erdincyasan.com/blog/postgresql-like-concat-vs-or/)
