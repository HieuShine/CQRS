using CQRS_Demo.Common.Services;
using Microsoft.AspNetCore.Mvc;

namespace CQRS_Demo.Controllers;

/// <summary>
/// API cung cấp vết thực thi (Live Pipeline Activity Stream) cho Dashboard UI
/// </summary>
[ApiController]
[Route("api/[controller]")]
public class ActivitiesController : ControllerBase
{
    private readonly IActivityLogService _activityLogService;

    public ActivitiesController(IActivityLogService activityLogService)
    {
        _activityLogService = activityLogService;
    }

    [HttpGet]
    public IActionResult GetLogs([FromQuery] int count = 50)
    {
        var logs = _activityLogService.GetRecentLogs(count);
        return Ok(logs);
    }

    [HttpDelete]
    public IActionResult ClearLogs()
    {
        _activityLogService.Clear();
        return Ok(new { message = "Đã dọn dẹp nhật ký hoạt động." });
    }
}
