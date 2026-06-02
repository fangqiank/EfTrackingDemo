# EfTrackingDemo / EF Core 变更跟踪演示

> EF Core change tracking behavior demo & performance benchmark — .NET 10 + SQLite

![Architecture](EfTrackingDemo-architecture.svg)

## Tech Stack

| Component | Version |
|---|---|
| .NET | 10.0 |
| EF Core | 10.0.8 (SQLite provider) |
| BenchmarkDotNet | 0.15.8 |
| Database | SQLite (file-based, temporary per run) |

## Architecture

Two independent projects sharing EF Core dependencies:

| Module | Project | Responsibility |
|---|---|---|
| EfTrackingDemo | Console app | Demonstrates AsTracking / AsNoTracking behavior differences via 3 test scenarios |
| EfTrackingBenchmark | BenchmarkDotNet | Performance benchmarks: 5 methods x 3 query counts (1/10/100) = 15 test cases |

Each project has its own `Customer` entity and `AppDbContext` (different namespaces). The benchmark project references the demo project only to share EF Core package dependencies.

### Data Flow

```
EfTrackingDemo (Console)
  Program.cs → AppDbContext → SQLite (ef_tracking_demo.db)
    ├─ Test 1: AsTracking (default)    → track entity → modify → SaveChanges generates UPDATE
    ├─ Test 2: AsNoTracking             → no tracking → SaveChanges generates no UPDATE
    └─ Test 3: 100x queries             → timing comparison

EfTrackingBenchmark (BenchmarkDotNet)
  Program.cs → EfTrackingBenchmarks → AppDbContext → SQLite (temp GUID.db)
    ├─ AsTracking                          [Baseline]
    ├─ AsNoTracking
    ├─ AsNoTrackingWithIdentityResolution
    ├─ AsTracking_ComplexQuery             (Where + OrderBy + Select projection)
    └─ AsNoTracking_ComplexQuery
  QuickTest.cs → fast validation (no BenchmarkDotNet)
```

## Quick Start

```bash
# Build
dotnet build EfTrackingDemo.slnx

# Run demo
dotnet run --project EfTrackingDemo/EfTrackingDemo.csproj

# Run benchmarks (must be Release mode)
dotnet run -c Release --project EfTrackingBenchmark/EfTrackingBenchmark.csproj

# Run benchmarks with HTML report
dotnet run -c Release --project EfTrackingBenchmark/EfTrackingBenchmark.csproj -- --exporters html

# Quick validation (no BenchmarkDotNet)
dotnet run -c Release --project EfTrackingBenchmark/EfTrackingBenchmark.csproj -- quick
```

## Benchmark Results Summary

| Method | QueryCount | Mean | Ratio | Allocated |
|---|---|---|---|---|
| **AsTracking** | 1 | 121.8 us | 1.01 | 48.36 KB |
| **AsNoTracking** | 1 | 112.7 us | 0.93 | 48.41 KB |
| AsNoTrackingWithIdentityResolution | 1 | 119.1 us | 0.98 | 49.76 KB |
| AsTracking_ComplexQuery | 1 | 318.9 us | 2.63 | 54.51 KB |
| AsNoTracking_ComplexQuery | 1 | 286.6 us | 2.37 | 55.59 KB |
| **AsTracking** | 10 | 124.0 us | **1.00** | 57.70 KB |
| AsNoTracking | 10 | 124.8 us | 1.01 | 52.86 KB |
| AsNoTrackingWithIdentityResolution | 10 | 146.8 us | 1.18 | 59.11 KB |
| AsTracking_ComplexQuery | 10 | 311.3 us | 2.51 | 54.51 KB |
| AsNoTracking_ComplexQuery | 10 | 344.5 us | 2.78 | 55.70 KB |
| **AsTracking** | 100 | 289.3 us | **1.00** | 154.17 KB |
| **AsNoTracking** | 100 | 216.1 us | **0.75** | 97.59 KB |
| AsNoTrackingWithIdentityResolution | 100 | 408.0 us | 1.41 | 155.57 KB |
| AsTracking_ComplexQuery | 100 | 328.8 us | 1.14 | 54.51 KB |
| AsNoTracking_ComplexQuery | 100 | 303.7 us | 1.05 | 55.70 KB |

### Key Findings

- **Simple queries**: AsNoTracking advantage grows with row count (1% at 1 row -> 25% at 100 rows)
- **Complex queries** (Where + OrderBy + Select projection): Tracking overhead is negligible compared to SQL execution cost
- **AsNoTrackingWithIdentityResolution**: Slower than AsTracking at scale due to identity dictionary overhead
- **Memory**: AsNoTracking allocates significantly less memory at 100 rows (97.59 KB vs 154.17 KB)

## Project Structure

```
EfTrackingDemo.slnx
├── EfTrackingDemo/                    # Demo console app
│   ├── Program.cs                     # 3 test scenarios with SQL logging
│   ├── Data/AppDbContext.cs           # Primary constructor, no OnModelCreating
│   └── Models/Customer.cs             # Id + Name (2 fields)
│
└── EfTrackingBenchmark/               # Benchmark project
    ├── Program.cs                     # Entry: BenchmarkDotNet or --quick
    ├── EfTrackingBenchmarks.cs        # 5 benchmarks x 3 params + CustomerProjection DTO
    ├── QuickTest.cs                   # Fast validation without BenchmarkDotNet
    ├── Customer.cs                    # Extended entity (5 fields)
    └── AppDbContext.cs                # OnModelCreating with indexes
```

## Notes

- Uses `.slnx` format (XML-based solution, not traditional `.sln`)
- SQLite does not support `DateTimeOffset` in ORDER BY clauses; time fields use `DateTime`
- Database initialization via `EnsureCreated()` + seed data, no Migrations
- C# features: nullable enable, implicit usings, primary constructors (C# 12), records
