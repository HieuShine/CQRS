using CQRS_Demo.Common.Services;
using CQRS_Demo.Features.Products.Queries.GetDatabaseStats;
using MediatR;
using Microsoft.AspNetCore.Mvc;

namespace CQRS_Demo.Controllers;

[ApiController]
[Route("api/database-stats")]
public class DatabaseStatsController : ControllerBase
{
    private readonly ISender _sender;
    private readonly ISyncSettingsService _syncSettings;

    public DatabaseStatsController(ISender sender, ISyncSettingsService syncSettings)
    {
        _sender = sender;
        _syncSettings = syncSettings;
    }

    [HttpGet]
    public async Task<ActionResult<DatabaseStatsDto>> GetStats()
    {
        var result = await _sender.Send(new GetDatabaseStatsQuery());
        return Ok(result);
    }

    [HttpPost("sync-mode")]
    public ActionResult SetSyncMode([FromBody] SyncModeRequest req)
    {
        if (!string.IsNullOrWhiteSpace(req.SyncMode))
        {
            _syncSettings.SyncMode = req.SyncMode;
        }
        if (req.EventualDelayMs >= 0)
        {
            _syncSettings.EventualDelayMs = req.EventualDelayMs;
        }
        return Ok(new
        {
            message = $"Đã chuyển Sync Mode sang: {_syncSettings.SyncMode}",
            syncMode = _syncSettings.SyncMode,
            delayMs = _syncSettings.EventualDelayMs
        });
    }
}

public class SyncModeRequest
{
    public string SyncMode { get; set; } = "Immediate";
    public int EventualDelayMs { get; set; } = 1500;
}
