using System.Diagnostics;
using System.Globalization;
using CQRS_Demo.Common.Services;
using CQRS_Demo.Infrastructure.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CQRS_Demo.Features.Products.Queries.Benchmark;

public class RunBenchmarkQueryHandler : IRequestHandler<RunBenchmarkQuery, BenchmarkResult>
{
    private readonly WriteDbContext _writeContext;
    private readonly ReadDbContext _readContext;
    private readonly IActivityLogService _activityLog;
    private static readonly CultureInfo VnCulture = new("vi-VN");

    private static readonly string[] SearchKeywords = new[]
    {
        "Apple", "Sony", "Dell", "Logitech", "Keychron", "Gaming", "Pro", "Ultra", "Wireless", "Edition", "Laptop", "Tai nghe"
    };

    public RunBenchmarkQueryHandler(
        WriteDbContext writeContext,
        ReadDbContext readContext,
        IActivityLogService activityLog)
    {
        _writeContext = writeContext;
        _readContext = readContext;
        _activityLog = activityLog;
    }

    public async Task<BenchmarkResult> Handle(RunBenchmarkQuery request, CancellationToken cancellationToken)
    {
        var totalRecords = await _readContext.Products.CountAsync(cancellationToken);
        var iterations = Math.Clamp(request.Iterations, 10, 200);

        var details = new List<BenchmarkStepLog>();
        double writeTotalMs = 0;
        double readTotalMs = 0;
        var rand = new Random();

        for (int i = 0; i < iterations; i++)
        {
            var keyword = SearchKeywords[rand.Next(SearchKeywords.Length)].ToLowerInvariant();

            var swWrite = Stopwatch.StartNew();
            var writeResults = await _writeContext.Products
                .Where(p => p.Name.ToLower().Contains(keyword) || p.Sku.ToLower().Contains(keyword) || p.Category.ToLower().Contains(keyword))
                .OrderByDescending(p => p.CreatedAt)
                .Take(20)
                .Select(p => new
                {
                    p.Id,
                    p.Name,
                    p.Sku,
                    p.Category,
                    p.Price,
                    FormattedPrice = p.Price.ToString("N0", VnCulture) + " đ",
                    p.StockQuantity,
                    Status = p.StockQuantity <= 0 ? "OutOfStock" : (p.StockQuantity <= 5 ? "LowStock" : "InStock")
                })
                .ToListAsync(cancellationToken);
            swWrite.Stop();
            var writeMs = swWrite.Elapsed.TotalMilliseconds;
            writeTotalMs += writeMs;

            var swRead = Stopwatch.StartNew();
            var readResults = await _readContext.Products
                .AsNoTracking()
                .Where(p => p.SearchVector.Contains(keyword))
                .OrderByDescending(p => p.CreatedAt)
                .Take(20)
                .Select(p => new
                {
                    p.Id,
                    p.Name,
                    p.Sku,
                    p.Category,
                    p.Price,
                    p.FormattedPrice,
                    p.StockQuantity,
                    Status = p.StockStatus
                })
                .ToListAsync(cancellationToken);
            swRead.Stop();
            var readMs = swRead.Elapsed.TotalMilliseconds;
            readTotalMs += readMs;

            if (i < 8)
            {
                details.Add(new BenchmarkStepLog
                {
                    QueryTerm = keyword,
                    WriteDbMs = Math.Round(writeMs, 2),
                    ReadDbMs = Math.Round(readMs, 2),
                    ResultCount = readResults.Count
                });
            }
        }

        var writeAvg = Math.Round(writeTotalMs / iterations, 2);
        var readAvg = Math.Round(readTotalMs / iterations, 2);
        var speedup = writeAvg > 0 ? Math.Round(((writeAvg - readAvg) / writeAvg) * 100, 1) : 0;

        var result = new BenchmarkResult
        {
            Iterations = iterations,
            TotalRecordsInDb = totalRecords,
            WriteDbTotalTimeMs = Math.Round(writeTotalMs, 2),
            ReadDbTotalTimeMs = Math.Round(readTotalMs, 2),
            WriteDbAvgTimeMs = writeAvg,
            ReadDbAvgTimeMs = readAvg,
            SpeedupPercent = Math.Max(0, speedup),
            SummaryText = $"Read DB (CQRS Flat Model) xử lý nhanh hơn Write DB khoảng {Math.Max(0, speedup)}% trên tập {totalRecords:N0} bản ghi.",
            Details = details
        };

        _activityLog.Log(
            category: "Benchmark",
            stage: "BenchmarkComplete",
            title: "[CQRS Benchmark Hoàn Tất]",
            detail: $"So sánh {iterations} queries: Read DB trung bình {readAvg}ms vs Write DB {writeAvg}ms (Nhanh hơn {Math.Max(0, speedup)}%).",
            status: "Success"
        );

        return result;
    }
}
