using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Authorization;
using SmartPOS.Application.DTOs;
using SmartPOS.Application.Services;

namespace SmartPOS.Api.Controllers;

[ApiController]
[Route("api/receipts")]
[Authorize]
public sealed class ReceiptsController(ReceiptService receipts) : ControllerBase
{
    [HttpGet("{saleId}")]
    public async Task<IActionResult> Get(string saleId, CancellationToken cancellationToken)
    {
        var document = await receipts.GetDocumentAsync(saleId, cancellationToken);
        return document is null ? NotFound() : Ok(document);
    }

    [HttpPost("{saleId}/print")]
    public async Task<IActionResult> Print(string saleId, [FromQuery] string format = "html",
        CancellationToken cancellationToken = default)
    {
        if (format.Equals("text", StringComparison.OrdinalIgnoreCase))
        {
            var text = await receipts.RenderTextAsync(saleId, cancellationToken);
            return string.IsNullOrEmpty(text) ? NotFound() : Content(text, "text/plain");
        }

        var html = await receipts.RenderHtmlAsync(saleId, cancellationToken);
        return string.IsNullOrEmpty(html) ? NotFound() : Content(html, "text/html");
    }

    [HttpPost("{saleId}/reprint")]
    [Authorize(Roles = "Admin,Manager")]
    public async Task<IActionResult> Reprint(string saleId, ReprintReceiptRequest request,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.Reason))
            return BadRequest(new { message = "Reprint reason is required" });

        var authorizedBy = User.Identity?.Name;
        if (string.IsNullOrWhiteSpace(authorizedBy))
            return Unauthorized();
        var reprint = await receipts.LogReprintAsync(saleId, request.Reason, authorizedBy, cancellationToken);
        if (reprint is null) return NotFound();
        return Ok(new { reprint, document = await receipts.GetDocumentAsync(saleId, cancellationToken) });
    }

    [HttpGet("reprints")]
    [Authorize(Roles = "Admin,Manager")]
    public IActionResult GetReprints() => Ok(receipts.GetReprints());
}
