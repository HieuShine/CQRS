using MediatR;

namespace CQRS_Demo.Features.Products.Queries.GetDatabaseStats;

public record GetDatabaseStatsQuery : IRequest<DatabaseStatsDto>;

public class DatabaseStatsDto
{
    public int WriteDbCount { get; set; }
    public int ReadDbCount { get; set; }
    public long TotalCommands { get; set; }
    public long TotalQueries { get; set; }
    public string SyncMode { get; set; } = "Immediate";
    public int EventualDelayMs { get; set; }
    public long WriteDbSizeBytes { get; set; }
    public long ReadDbSizeBytes { get; set; }
    public string WriteDbSizeFormatted { get; set; } = string.Empty;
    public string ReadDbSizeFormatted { get; set; } = string.Empty;
    public bool IsInSync => WriteDbCount == ReadDbCount;
}
