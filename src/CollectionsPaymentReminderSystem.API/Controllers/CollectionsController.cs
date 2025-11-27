using CollectionsPaymentReminderSystem.Application.Interfaces;
using Microsoft.AspNetCore.Mvc;

namespace CollectionsPaymentReminderSystem.API.Controllers;

[ApiController]
[Route("api/[controller]")]
public class CollectionsController : ControllerBase
{
    private readonly IBucketingService _bucketingService;
    private readonly ILogger<CollectionsController> _logger;

    public CollectionsController(IBucketingService bucketingService, ILogger<CollectionsController> logger)
    {
        _bucketingService = bucketingService;
        _logger = logger;
    }

    /// <summary>
    /// Get bucket statistics
    /// </summary>
    [HttpGet("buckets")]
    [ProducesResponseType(typeof(Dictionary<int, int>), StatusCodes.Status200OK)]
    public async Task<ActionResult<Dictionary<int, int>>> GetBuckets()
    {
        var stats = await _bucketingService.GetBucketStatisticsAsync();
        return Ok(stats);
    }

    /// <summary>
    /// Manually trigger bucket update
    /// </summary>
    [HttpPost("buckets/update")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public async Task<ActionResult> UpdateBuckets()
    {
        var updatedCount = await _bucketingService.UpdateBucketsAsync();
        return Ok(new { message = "Buckets updated", updatedCount });
    }
}
