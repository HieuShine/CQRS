using MediatR;

namespace CQRS_Demo.Features.Products.Commands.SeedBulk;

public record SeedBulkProductsCommand(int Count = 1000, bool ClearExisting = false) : IRequest<SeedBulkResult>;

public class SeedBulkResult
{
    public int GeneratedCount { get; set; }
    public long ElapsedMilliseconds { get; set; }
    public int TotalWriteDbRecords { get; set; }
    public int TotalReadDbRecords { get; set; }
    public string Message { get; set; } = string.Empty;
}
