using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartPOS.Application.DTOs;
using SmartPOS.Application.Services;

namespace SmartPOS.Api.Controllers;

[ApiController]
[Route("api/inventory")]
[Authorize(Roles = "Admin,Manager,InventoryStaff")]
public sealed class InventoryController(InventoryService inventory) : ControllerBase
{
    [HttpGet]
    public IActionResult Get([FromQuery] int? storeId, [FromQuery] int? productId)
        => Ok(inventory.GetBalances(storeId, productId));

    [HttpGet("alerts")]
    public IActionResult Alerts([FromQuery] int? storeId)
        => Ok(inventory.GetBalances(storeId).Where(b => b.LowStock));

    [HttpGet("history")]
    public IActionResult History([FromQuery] int? storeId, [FromQuery] int? productId)
        => Ok(inventory.GetMovements(storeId, productId));

    [HttpPost("stock-in")]
    [Authorize(Roles = "Admin,Manager,InventoryStaff")]
    public IActionResult StockIn(InventoryChangeRequest request)
        => Operation(inventory.StockIn(request));

    [HttpPost("stock-out")]
    [Authorize(Roles = "Admin,Manager,InventoryStaff")]
    public IActionResult StockOut(InventoryChangeRequest request)
        => Operation(inventory.StockOut(request));

    [HttpPut("adjust")]
    [Authorize(Roles = "Admin,Manager")]
    public IActionResult Adjust(InventoryAdjustmentRequest request)
        => Operation(inventory.Adjust(request));

    [HttpPost("transfer")]
    [Authorize(Roles = "Admin,Manager,InventoryStaff")]
    public IActionResult Transfer(InventoryTransferRequest request)
        => Operation(inventory.Transfer(request));

    private IActionResult Operation(InventoryOperationResult result) => result.Status switch
    {
        "success" => Ok(new { message = "Inventory updated" }),
        "invalid" => BadRequest(new { message = result.Message }),
        "not_found" => NotFound(new { message = result.Message }),
        _ => StatusCode(500)
    };
}
