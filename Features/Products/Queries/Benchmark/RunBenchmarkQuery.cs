using MediatR;

namespace CQRS_Demo.Features.Products.Queries.Benchmark;

public record RunBenchmarkQuery(int Iterations = 50) : IRequest<BenchmarkResult>;

public class BenchmarkResult
{
    public int Iterations { get; set; }
    public int TotalRecordsInDb { get; set; }
    public double WriteDbTotalTimeMs { get; set; }
    public double ReadDbTotalTimeMs { get; set; }
    public double WriteDbAvgTimeMs { get; set; }
    public double ReadDbAvgTimeMs { get; set; }
    public double SpeedupPercent { get; set; }
    public string SummaryText { get; set; } = string.Empty;
    public List<BenchmarkStepLog> Details { get; set; } = new();
}

public class BenchmarkStepLog
{
    public string QueryTerm { get; set; } = string.Empty;
    public double WriteDbMs { get; set; }
    public double ReadDbMs { get; set; }
    public int ResultCount { get; set; }
}
