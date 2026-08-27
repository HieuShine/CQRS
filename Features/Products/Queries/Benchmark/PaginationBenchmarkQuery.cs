using MediatR;

namespace CQRS_Demo.Features.Products.Queries.Benchmark;

public record PaginationBenchmarkQuery(int TargetDeepPage = 50, int PageSize = 10) : IRequest<PaginationBenchmarkResult>;

public class PaginationBenchmarkResult
{
    public int TargetDeepPage { get; set; }
    public int RecordsSkippedInOffset { get; set; }
    public double OffsetTimeMs { get; set; }
    public double KeysetTimeMs { get; set; }
    public double SpeedupPercent { get; set; }
    public string SummaryText { get; set; } = string.Empty;
    public string Explanation { get; set; } = string.Empty;
}
