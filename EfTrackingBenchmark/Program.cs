using BenchmarkDotNet.Running;

public class Program
{
    public static void Main(string[] args)
    {
        Console.WriteLine("=== EF Core Tracking vs NoTracking Benchmark ===\n");

#if DEBUG
        Console.WriteLine("⚠️  请在 Release 模式下运行以获得准确结果：dotnet run -c Release\n");
#endif

        // 支持通过命令行参数选择测试模式
        if (args.Length > 0 && args[0] == "quick")
        {
            QuickTest.RunAsync().GetAwaiter().GetResult();
        }
        else
        {
            var summary = BenchmarkRunner.Run<EfTrackingBenchmarks>();

            Console.WriteLine("\n=== Benchmark 完成 ===");
            Console.WriteLine($"总耗时: {summary.TotalTime}");
            Console.WriteLine($"测试用例数: {summary.BenchmarksCases.Length}");
        }
    }
}
