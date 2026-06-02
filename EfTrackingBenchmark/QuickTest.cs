using EfTrackingBenchmark;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;

public static class QuickTest
{
    public static async Task RunAsync()
    {
        Console.WriteLine("快速验证测试...\n");

        var dbPath = Path.Combine(Path.GetTempPath(), $"quick_test_{Guid.NewGuid()}.db");
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite($"Data Source={dbPath}")
            .Options;

        using (var db = new AppDbContext(options))
        {
            db.Database.EnsureCreated();
            var customers = Enumerable.Range(0, 10000)
                .Select(i => new Customer
                {
                    Name = $"Customer_{i:D5}",
                    Email = $"customer{i}@example.com",
                    Phone = $"{10000000000 + i}",
                    CreatedAt = new DateTime(2024, 1, 1).AddDays(-i)
                });
            db.Customers.AddRange(customers);
            await db.SaveChangesAsync();
        }

        var testCounts = new[] { 10, 100, 1000, 5000 };

        foreach (var count in testCounts)
        {
            Console.WriteLine($"📊 查询 {count} 条记录:");

            var trackingTime = MeasureTime(() =>
            {
                using var db = new AppDbContext(options);
                return db.Customers.Take(count).ToList();
            });

            var noTrackingTime = MeasureTime(() =>
            {
                using var db = new AppDbContext(options);
                return db.Customers.AsNoTracking().Take(count).ToList();
            });

            var improvement = ((trackingTime - noTrackingTime) / trackingTime) * 100;

            Console.WriteLine($"  AsTracking:   {trackingTime:F3}ms");
            Console.WriteLine($"  AsNoTracking: {noTrackingTime:F3}ms");
            Console.WriteLine($"  性能提升:     {improvement:F1}%\n");
        }

        // 使用 EnsureDeleted 可靠清理数据库及 WAL/SHM 文件
        using (var cleanupDb = new AppDbContext(options))
        {
            cleanupDb.Database.EnsureDeleted();
        }

        Console.WriteLine("✅ 快速测试完成！");
    }

    private static double MeasureTime(Func<object> action)
    {
        action(); // 预热

        var times = new List<double>();
        for (int i = 0; i < 5; i++)
        {
            var sw = Stopwatch.StartNew();
            action();
            sw.Stop();
            times.Add(sw.Elapsed.TotalMilliseconds);
        }

        return times.Average();
    }
}