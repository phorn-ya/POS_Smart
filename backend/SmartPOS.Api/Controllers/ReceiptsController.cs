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
    public IActionResult Get(string saleId)
    {
        var document = receipts.GetDocument(saleId);
        return document is null ? NotFound() : Ok(document);
    }

    [HttpPost("{saleId}/print")]
    public IActionResult Print(string saleId, [FromQuery] string format = "html")
    {
        if (format.Equals("text", StringComparison.OrdinalIgnoreCase))
        {
            var text = receipts.RenderText(saleId);
            return string.IsNullOrEmpty(text) ? NotFound() : Content(text, "text/plain");
        }

        var html = receipts.RenderHtml(saleId);
        return string.IsNullOrEmpty(html) ? NotFound() : Content(html, "text/html");
    }

    [HttpPost("{saleId}/reprint")]
    [Authorize(Roles = "Admin,Manager")]
    public IActionResult Reprint(string saleId, ReprintReceiptRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Reason))
            return BadRequest(new { message = "Reprint reason is required" });

        var authorizedBy = User.Identity?.Name;
        if (string.IsNullOrWhiteSpace(authorizedBy))
            return Unauthorized();
        var reprint = receipts.LogReprint(saleId, request.Reason, authorizedBy);
        if (reprint is null) return NotFound();
        return Ok(new { reprint, document = receipts.GetDocument(saleId) });
    }

    [HttpGet("reprints")]
    [Authorize(Roles = "Admin,Manager")]
    public IActionResult GetReprints() => Ok(receipts.GetReprints());
}
