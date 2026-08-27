using System.Diagnostics;
using CQRS_Demo.Infrastructure.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;

namespace CQRS_Demo.Features.Products.Queries.Benchmark;

public class PaginationBenchmarkHandler : IRequestHandler<PaginationBenchmarkQuery, PaginationBenchmarkResult>
{
    private readonly ReadDbContext _readContext;

    public PaginationBenchmarkHandler(ReadDbContext readContext)
    {
        _readContext = readContext;
    }

    public async Task<PaginationBenchmarkResult> Handle(PaginationBenchmarkQuery request, CancellationToken cancellationToken)
    {
        var total = await _readContext.Products.CountAsync(cancellationToken);
        var deepPage = Math.Clamp(request.TargetDeepPage, 10, Math.Max(10, total / request.PageSize));
        var skipCount = (deepPage - 1) * request.PageSize;

        // 1. TEST OFFSET PAGINATION (Skip O(N))
        var swOffset = Stopwatch.StartNew();
        var offsetItems = await _readContext.Products
            .AsNoTracking()
            .OrderByDescending(p => p.CreatedAt)
            .ThenByDescending(p => p.Id)
            .Skip(skipCount)
            .Take(request.PageSize)
            .ToListAsync(cancellationToken);
        swOffset.Stop();
        var offsetMs = Math.Max(0.1, swOffset.Elapsed.TotalMilliseconds);

        // Lấy cursor mốc cho Keyset
        var pivot = await _readContext.Products
            .AsNoTracking()
            .OrderByDescending(p => p.CreatedAt)
            .ThenByDescending(p => p.Id)
            .Skip(Math.Max(0, skipCount - 1))
            .Take(1)
            .FirstOrDefaultAsync(cancellationToken);

        // 2. TEST KEYSET PAGINATION (Seek Index O(1))
        var swKeyset = Stopwatch.StartNew();
        var keysetQuery = _readContext.Products.AsNoTracking();
        if (pivot != null)
        {
            keysetQuery = keysetQuery.Where(p => p.CreatedAt < pivot.CreatedAt || (p.CreatedAt == pivot.CreatedAt && p.Id != pivot.Id));
        }
        var keysetItems = await keysetQuery
            .OrderByDescending(p => p.CreatedAt)
            .ThenByDescending(p => p.Id)
            .Take(request.PageSize)
            .ToListAsync(cancellationToken);
        swKeyset.Stop();
        var keysetMs = Math.Max(0.05, swKeyset.Elapsed.TotalMilliseconds);

        var speedup = Math.Round(((offsetMs - keysetMs) / offsetMs) * 100, 1);

        return new PaginationBenchmarkResult
        {
            TargetDeepPage = deepPage,
            RecordsSkippedInOffset = skipCount,
            OffsetTimeMs = Math.Round(offsetMs, 2),
            KeysetTimeMs = Math.Round(keysetMs, 2),
            SpeedupPercent = Math.Max(0, speedup),
            SummaryText = $"Ở trang sâu {deepPage} (bỏ qua {skipCount:N0} dòng), Keyset Pagination nhanh hơn Offset {Math.Max(0, speedup)}%!",
            Explanation = "Offset phải quét tuần tự qua toàn bộ các dòng trước đó trong bộ nhớ SQLite rồi mới lấy dữ liệu. Keyset tận dụng Composite Index IX_Products_Keyset_CreatedAt_Id nhảy trực tiếp vào vị trí cần lấy."
        };
    }
}
