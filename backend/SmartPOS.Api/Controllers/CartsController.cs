using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartPOS.Application.DTOs;
using SmartPOS.Application.Services;

namespace SmartPOS.Api.Controllers;

[ApiController]
[Route("api/carts")]
[Authorize(Roles = "Admin,Manager,Cashier")]
public sealed class CartsController(BarcodeScannerService scanner) : ControllerBase
{
    [HttpPost]
    public IActionResult Create()
    {
        var cart = scanner.CreateCart();
        return Created($"/api/carts/{cart.Id}", cart);
    }

    [HttpGet("{cartId}")]
    public IActionResult Get(string cartId)
    {
        var cart = scanner.GetCart(cartId);
        return cart is null ? NotFound(new { message = "Cart not found" }) : Ok(cart);
    }

    [HttpPost("{cartId}/scan")]
    public async Task<IActionResult> Scan(string cartId, BarcodeScanRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Barcode))
            return BadRequest(new { message = "Barcode is required" });

        var result = await scanner.ScanAsync(cartId, request.Barcode, cancellationToken);
        return result.Status switch
        {
            "success" => Ok(result.Cart),
            "unknown_barcode" => NotFound(new { message = result.Message }),
            "inactive_product" => Conflict(new { message = result.Message }),
            "stock_limit" => Conflict(new { message = result.Message }),
            "cart_not_found" => NotFound(new { message = result.Message }),
            _ => StatusCode(500)
        };
    }

    [HttpDelete("{cartId}/items/{productId:int}")]
    public IActionResult RemoveItem(string cartId, int productId)
    {
        var cart = scanner.RemoveItem(cartId, productId);
        return cart is null ? NotFound(new { message = "Cart not found" }) : Ok(cart);
    }

    [HttpPut("{cartId}/items/{productId:int}/quantity")]
    public async Task<IActionResult> SetQuantity(string cartId, int productId, SetCartQuantityRequest request,
        CancellationToken cancellationToken)
    {
        var result = await scanner.SetQuantityAsync(cartId, productId, request.Quantity, cancellationToken);
        return result.Status switch
        {
            "success" => Ok(result.Cart),
            "invalid" => BadRequest(new { message = result.Message }),
            "item_not_found" => NotFound(new { message = result.Message }),
            "cart_not_found" => NotFound(new { message = result.Message }),
            "stock_limit" => Conflict(new { message = result.Message }),
            _ => StatusCode(500)
        };
    }

    [HttpDelete("{cartId}")]
    public IActionResult Delete(string cartId)
        => scanner.DeleteCart(cartId) ? NoContent() : NotFound();
}
