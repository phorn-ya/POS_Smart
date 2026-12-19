using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartPOS.Application.Services;

namespace SmartPOS.Api.Controllers;

[ApiController]
[Route("api/reports")]
[Authorize(Roles = "Admin,Manager")]
public sealed class ReportsController(ReportingService reports) : ControllerBase
{
    [HttpGet("dashboard")]
    public async Task<IActionResult> Dashboard([FromQuery] DateTimeOffset? at,
        CancellationToken cancellationToken)
        => Ok(await reports.DashboardAsync(at, cancellationToken));

    [HttpGet("daily")]
    public async Task<IActionResult> Daily([FromQuery] DateTimeOffset? date,
        CancellationToken cancellationToken)
    {
        var at = date ?? DateTimeOffset.UtcNow;
        var start = new DateTimeOffset(at.Year, at.Month, at.Day, 0, 0, 0, at.Offset);
        return Ok(await reports.RevenueAsync(start, start.AddDays(1).AddTicks(-1), cancellationToken));
    }

    [HttpGet("weekly")]
    public async Task<IActionResult> Weekly([FromQuery] DateTimeOffset? date,
        CancellationToken cancellationToken)
    {
        var at = date ?? DateTimeOffset.UtcNow;
        var offset = ((int)at.DayOfWeek - (int)DayOfWeek.Monday + 7) % 7;
        var monday = at.AddDays(-offset);
        var start = new DateTimeOffset(monday.Year, monday.Month, monday.Day, 0, 0, 0, at.Offset);
        return Ok(await reports.RevenueAsync(start, start.AddDays(7).AddTicks(-1), cancellationToken));
    }

    [HttpGet("monthly")]
    public async Task<IActionResult> Monthly([FromQuery] int? year, [FromQuery] int? month,
        CancellationToken cancellationToken)
    {
        var at = DateTimeOffset.UtcNow;
        var selectedYear = year ?? at.Year;
        var selectedMonth = month ?? at.Month;
        if (selectedYear < 1 || selectedMonth < 1 || selectedMonth > 12)
            return BadRequest(new { message = "Invalid year or month" });
        var start = new DateTimeOffset(selectedYear, selectedMonth, 1, 0, 0, 0, at.Offset);
        return Ok(await reports.RevenueAsync(start, start.AddMonths(1).AddTicks(-1), cancellationToken));
    }

    [HttpGet("revenue")]
    public async Task<IActionResult> Revenue([FromQuery] DateTimeOffset from,
        [FromQuery] DateTimeOffset to, CancellationToken cancellationToken)
    {
        if (to < from) return BadRequest(new { message = "To date must be on or after from date" });
        return Ok(await reports.RevenueAsync(from, to, cancellationToken));
    }

    [HttpGet("best-selling")]
    public async Task<IActionResult> BestSelling([FromQuery] DateTimeOffset? from,
        [FromQuery] DateTimeOffset? to, [FromQuery] int limit = 10,
        CancellationToken cancellationToken = default)
        => Ok(await reports.BestSellingAsync(from, to, limit, cancellationToken));

    [HttpGet("low-stock")]
    public async Task<IActionResult> LowStock([FromQuery] int? storeId,
        CancellationToken cancellationToken)
        => Ok(await reports.LowStockAsync(storeId, cancellationToken));

    [HttpGet("cashiers")]
    public async Task<IActionResult> Cashiers([FromQuery] DateTimeOffset? from,
        [FromQuery] DateTimeOffset? to, CancellationToken cancellationToken)
        => Ok(await reports.CashierPerformanceAsync(from, to, cancellationToken));
}
