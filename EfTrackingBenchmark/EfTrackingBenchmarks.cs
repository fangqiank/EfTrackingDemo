using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Columns;
using BenchmarkDotNet.Configs;
using EfTrackingBenchmark;
using Microsoft.EntityFrameworkCore;
using AppDbContext = EfTrackingBenchmark.AppDbContext;

[MemoryDiagnoser]
[Config(typeof(CustomConfig))]
public class EfTrackingBenchmarks
{
    public record CustomerProjection(int Id, string Name, string Email);

    private DbContextOptions<AppDbContext> _options = null!;
    private const int SeedCount = 1000;
    private static readonly DateTime SeedBaseDate = new(2024, 1, 1);

    [Params(1, 10, 100)]
    public int QueryCount { get; set; }

    [GlobalSetup]
    public void Setup()
    {
        var dbPath = Path.Combine(Path.GetTempPath(), $"ef_benchmark_{Guid.NewGuid()}.db");

        _options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite($"Data Source={dbPath}")
            .Options;

        // 初始化数据库
        using var db = new AppDbContext(_options);
        db.Database.EnsureCreated();

        // 批量插入种子数据
        if (!db.Customers.Any())
        {
            var customers = new List<Customer>(SeedCount);
            for (int i = 0; i < SeedCount; i++)
            {
                customers.Add(new Customer
                {
                    Name = $"Customer_{i:D5}",
                    Email = $"customer{i}@example.com",
                    Phone = $"{10000000000 + i}",
                    CreatedAt = SeedBaseDate.AddDays(-i)
                });
            }

            db.ChangeTracker.AutoDetectChangesEnabled = false;
            db.Customers.AddRange(customers);
            db.SaveChanges();
            db.ChangeTracker.AutoDetectChangesEnabled = true;
        }
    }

    [GlobalCleanup]
    public void Cleanup()
    {
        // 清理测试数据库文件
        if (_options is DbContextOptions<AppDbContext> options)
        {
            using var db = new AppDbContext(options);
            db.Database.EnsureDeleted();
        }
    }

    [Benchmark(Baseline = true, Description = "AsTracking")]
    public List<Customer> AsTracking()
    {
        using var db = new AppDbContext(_options);
        return db.Customers.Take(QueryCount).ToList();
    }

    [Benchmark(Description = "AsNoTracking")]
    public List<Customer> AsNoTracking()
    {
        using var db = new AppDbContext(_options);
        return db.Customers.AsNoTracking().Take(QueryCount).ToList();
    }

    [Benchmark(Description = "AsNoTrackingWithIdentityResolution")]
    public List<Customer> AsNoTrackingWithIdentityResolution()
    {
        using var db = new AppDbContext(_options);
        return db.Customers.AsNoTrackingWithIdentityResolution().Take(QueryCount).ToList();
    }

    [Benchmark(Description = "AsTracking_ComplexQuery")]
    public List<CustomerProjection> AsTrackingComplexQuery()
    {
        using var db = new AppDbContext(_options);
        return db.Customers
            .Where(c => c.Name.Contains("Customer_5"))
            .OrderBy(c => c.CreatedAt)
            .Take(QueryCount)
            .Select(c => new CustomerProjection(c.Id, c.Name, c.Email))
            .ToList();
    }

    [Benchmark(Description = "AsNoTracking_ComplexQuery")]
    public List<CustomerProjection> AsNoTrackingComplexQuery()
    {
        using var db = new AppDbContext(_options);
        return db.Customers
            .AsNoTracking()
            .Where(c => c.Name.Contains("Customer_5"))
            .OrderBy(c => c.CreatedAt)
            .Take(QueryCount)
            .Select(c => new CustomerProjection(c.Id, c.Name, c.Email))
            .ToList();
    }
}

public class CustomConfig : ManualConfig
{
    public CustomConfig()
    {
        AddColumn(
            StatisticColumn.Mean,
            StatisticColumn.StdDev,
            StatisticColumn.Median,
            StatisticColumn.OperationsPerSecond
        );
        AddDiagnoser(BenchmarkDotNet.Diagnosers.MemoryDiagnoser.Default);
    }
}