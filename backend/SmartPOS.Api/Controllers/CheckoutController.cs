using Microsoft.AspNetCore.Mvc;
using SmartPOS.Application.DTOs;
using SmartPOS.Application.Services;

namespace SmartPOS.Api.Controllers;

[ApiController]
[Route("api")]
public sealed class CheckoutController(CheckoutService checkout) : ControllerBase
{
    [HttpPost("carts/{cartId}/checkout")]
    public async Task<IActionResult> Complete(string cartId, CompleteSaleRequest request,
        CancellationToken cancellationToken)
    {
        var result = await checkout.CompleteAsync(cartId, request, cancellationToken);
        return result.Status switch
        {
            "success" => Ok(result.Receipt),
            "invalid" => BadRequest(new { message = result.Message }),
            "not_found" => NotFound(new { message = result.Message }),
            _ => StatusCode(500)
        };
    }

    [HttpPost("carts/{cartId}/cancel")]
    public IActionResult Cancel(string cartId)
        => checkout.Cancel(cartId) ? Ok(new { message = "Transaction cancelled" }) : NotFound();

    [HttpGet("receipts/{saleId}")]
    public IActionResult GetReceipt(string saleId)
    {
        var receipt = checkout.GetReceipt(saleId);
        return receipt is null ? NotFound() : Ok(receipt);
    }
}
