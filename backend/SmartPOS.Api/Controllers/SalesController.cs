using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartPOS.Application.DTOs;
using SmartPOS.Application.Services;

namespace SmartPOS.Api.Controllers;

[ApiController]
[Route("api/sales")]
[Authorize(Roles = "Admin,Manager,Cashier")]
public sealed class SalesController(SalesService sales) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> Search([FromQuery] string? receiptNumber, [FromQuery] DateTimeOffset? from,
        [FromQuery] DateTimeOffset? to, [FromQuery] string? cashier, CancellationToken cancellationToken)
        => Ok(await sales.SearchAsync(receiptNumber, from, to, cashier, cancellationToken));

    [HttpGet("{id}")]
    public async Task<IActionResult> Get(string id, CancellationToken cancellationToken)
    {
        var sale = await sales.GetAsync(id, cancellationToken);
        return sale is null ? NotFound() : Ok(sale);
    }

    [HttpPost("{id}/void")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<IActionResult> Void(string id, VoidSaleRequest request, CancellationToken cancellationToken)
        => Operation(await sales.VoidAsync(id, request, User.Identity?.Name ?? "Unknown", cancellationToken));

    [HttpPost("{id}/refund")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<IActionResult> Refund(string id, RefundSaleRequest request, CancellationToken cancellationToken)
        => Operation(await sales.RefundAsync(id, request, User.Identity?.Name ?? "Unknown", cancellationToken));

    [HttpGet("cashiers/{cashierName}")]
    public async Task<IActionResult> CashierHistory(string cashierName, CancellationToken cancellationToken)
        => Ok(await sales.SearchAsync(null, null, null, cashierName, cancellationToken));

    private IActionResult Operation(SaleOperationResult result) => result.Status switch
    {
        "success" => Ok(result.Sale),
        "invalid" => BadRequest(new { message = result.Message }),
        "not_found" => NotFound(new { message = result.Message }),
        _ => StatusCode(500)
    };
}
