using CQRS_Demo.Common.Services;
using CQRS_Demo.Infrastructure.Persistence;
using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;

namespace CQRS_Demo.Features.Products.Queries.GetDatabaseStats;

public class GetDatabaseStatsQueryHandler : IRequestHandler<GetDatabaseStatsQuery, DatabaseStatsDto>
{
    private readonly WriteDbContext _writeContext;
    private readonly ReadDbContext _readContext;
    private readonly ISyncSettingsService _syncSettings;
    private readonly IHostEnvironment _env;

    public GetDatabaseStatsQueryHandler(
        WriteDbContext writeContext,
        ReadDbContext readContext,
        ISyncSettingsService syncSettings,
        IHostEnvironment env)
    {
        _writeContext = writeContext;
        _readContext = readContext;
        _syncSettings = syncSettings;
        _env = env;
    }

    public async Task<DatabaseStatsDto> Handle(GetDatabaseStatsQuery request, CancellationToken cancellationToken)
    {
        var writeCount = await _writeContext.Products.CountAsync(cancellationToken);
        var readCount = await _readContext.Products.CountAsync(cancellationToken);

        var writeDbFile = new FileInfo(Path.Combine(_env.ContentRootPath, "write_cqrs.db"));
        var readDbFile = new FileInfo(Path.Combine(_env.ContentRootPath, "read_cqrs.db"));

        long writeSize = writeDbFile.Exists ? writeDbFile.Length : 0;
        long readSize = readDbFile.Exists ? readDbFile.Length : 0;

        return new DatabaseStatsDto
        {
            WriteDbCount = writeCount,
            ReadDbCount = readCount,
            TotalCommands = _syncSettings.TotalCommandsCount,
            TotalQueries = _syncSettings.TotalQueriesCount,
            SyncMode = _syncSettings.SyncMode,
            EventualDelayMs = _syncSettings.EventualDelayMs,
            WriteDbSizeBytes = writeSize,
            ReadDbSizeBytes = readSize,
            WriteDbSizeFormatted = FormatFileSize(writeSize),
            ReadDbSizeFormatted = FormatFileSize(readSize)
        };
    }

    private static string FormatFileSize(long bytes)
    {
        if (bytes >= 1024 * 1024)
            return $"{(bytes / 1024.0 / 1024.0):F2} MB";
        if (bytes >= 1024)
            return $"{(bytes / 1024.0):F2} KB";
        return $"{bytes} B";
    }
}
