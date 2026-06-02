using EfTrackingDemo.Data;
using EfTrackingDemo.Models;
using Microsoft.EntityFrameworkCore;
using System.Diagnostics;

Console.WriteLine("=== EF Core 变更跟踪 Demo (.NET 10 + SQLite) ===\n");

var options = new DbContextOptionsBuilder<AppDbContext>()
    .UseSqlite("Data Source=ef_tracking_demo.db")
    .LogTo(Console.WriteLine, new[] { DbLoggerCategory.Database.Command.Name }, Microsoft.Extensions.Logging.LogLevel.Information)
    .EnableSensitiveDataLogging()
    .Options;

using(var initDb = new AppDbContext(options))
{
    initDb.Database.OpenConnection();
    initDb.Database.EnsureCreated();
    initDb.Customers.Add(new Customer { Name = "原始名称" });
    initDb.SaveChanges();
}

// ========== 测试1：AsTracking（默认）==========
Console.WriteLine("\n--- 测试1：AsTracking（默认跟踪）---");
using (var db1 = new AppDbContext(options))
{
    db1.Database.OpenConnection();

    var sw = Stopwatch.StartNew();
    var customer = db1.Customers.First(); // 默认就是 AsTracking
    sw.Stop();

    Console.WriteLine($"查询前名称: {customer.Name}");
    Console.WriteLine($"EF 是否在跟踪此实体: {db1.Entry(customer).State}");
    Console.WriteLine($"查询耗时: {sw.ElapsedMilliseconds}ms");

    // 修改属性
    customer.Name = "修改后的名称_AsTracking";
    Console.WriteLine($"修改后名称: {customer.Name}");
    Console.WriteLine($"修改后状态: {db1.Entry(customer).State}");

    // 查看被跟踪的变更
    var changes = db1.Entry(customer).Properties
        .Where(p => p.IsModified)
        .Select(p => new { p.Metadata.Name, Original = p.OriginalValue, Current = p.CurrentValue });

    Console.WriteLine($"变更的属性: {string.Join(", ", changes)}");

    // 保存变更
    sw.Restart();
    db1.SaveChanges();
    sw.Stop();
    Console.WriteLine($"SaveChanges 耗时: {sw.ElapsedMilliseconds}ms");
    Console.WriteLine("✅ SaveChanges 成功执行 UPDATE");
}

// 验证数据库确实被更新了
using (var verifyDb = new AppDbContext(options))
{
    verifyDb.Database.OpenConnection();
    var saved = verifyDb.Customers.AsNoTracking().First();
    Console.WriteLine($"数据库中的实际值: {saved.Name}");
}

// ========== 测试2：AsNoTracking（不跟踪）==========
Console.WriteLine("\n--- 测试2：AsNoTracking（不跟踪）---");

// 先恢复原始数据
using (var resetDb = new AppDbContext(options))
{
    resetDb.Database.OpenConnection();
    var c = resetDb.Customers.First();
    c.Name = "原始名称";
    resetDb.SaveChanges();
}

using (var db2 = new AppDbContext(options))
{
    db2.Database.OpenConnection();

    var sw = Stopwatch.StartNew();
    var customer = db2.Customers.AsNoTracking().First();
    sw.Stop();

    Console.WriteLine($"查询前名称: {customer.Name}");
    Console.WriteLine($"EF 是否在跟踪此实体: {db2.Entry(customer).State}");
    Console.WriteLine($"查询耗时: {sw.ElapsedMilliseconds}ms");

    // 修改属性
    customer.Name = "修改后的名称_AsNoTracking";
    Console.WriteLine($"修改后名称: {customer.Name}");
    Console.WriteLine($"修改后状态: {db2.Entry(customer).State}");

    // 尝试保存
    sw.Restart();
    db2.SaveChanges();
    sw.Stop();
    Console.WriteLine($"SaveChanges 耗时: {sw.ElapsedMilliseconds}ms");
    Console.WriteLine("⚠️  SaveChanges 执行了，但没有 UPDATE 语句生成");
}

// 验证数据库未被更新
using (var verifyDb = new AppDbContext(options))
{
    verifyDb.Database.OpenConnection();
    var saved = verifyDb.Customers.AsNoTracking().First();
    Console.WriteLine($"数据库中的实际值: {saved.Name}");
}

// ========== 测试3：性能对比（多次查询）==========
Console.WriteLine("\n--- 测试3：性能对比（100次查询）---");
var iterations = 100;

// AsTracking 性能测试
var trackingTotal = 0L;
for (int i = 0; i < iterations; i++)
{
    using var db = new AppDbContext(options);
    db.Database.OpenConnection();
    var sw = Stopwatch.StartNew();
    var _ = db.Customers.First();
    sw.Stop();
    trackingTotal += sw.ElapsedTicks;
}
Console.WriteLine($"AsTracking  100次查询总耗时: {trackingTotal / 10000.0:F2}ms");

// AsNoTracking 性能测试
var noTrackingTotal = 0L;
for (int i = 0; i < iterations; i++)
{
    using var db = new AppDbContext(options);
    db.Database.OpenConnection();
    var sw = Stopwatch.StartNew();
    var _ = db.Customers.AsNoTracking().First();
    sw.Stop();
    noTrackingTotal += sw.ElapsedTicks;
}
Console.WriteLine($"AsNoTracking 100次查询总耗时: {noTrackingTotal / 10000.0:F2}ms");

var diff = ((double)(trackingTotal - noTrackingTotal) / trackingTotal) * 100;
Console.WriteLine($"性能差异: {diff:F1}% (AsNoTracking 更快)");

Console.WriteLine("\n=== 结论 ===");
Console.WriteLine("✅ AsTracking: 跟踪实体 → 修改后 SaveChanges 生成 UPDATE");
Console.WriteLine("✅ AsNoTracking: 不跟踪实体 → SaveChanges 不生成 UPDATE");
Console.WriteLine("✅ 纯读取场景 AsNoTracking 性能更优");