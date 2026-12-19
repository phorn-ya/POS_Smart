using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SmartPOS.Application.DTOs;
using SmartPOS.Application.Services;
using SmartPOS.Domain.Enums;

namespace SmartPOS.Api.Controllers;

[ApiController]
[Route("api/payments")]
[Authorize(Roles = "Admin,Manager,Cashier")]
public sealed class PaymentsController(PaymentService payments) : ControllerBase
{
    [HttpGet]
    public IActionResult GetAll([FromQuery] PaymentStatus? status, [FromQuery] PaymentMethod? method)
        => Ok(payments.GetAll(status, method));

    [HttpGet("{id}")]
    public IActionResult Get(string id)
    {
        var payment = payments.Get(id);
        return payment is null ? NotFound() : Ok(payment);
    }

    [HttpPost]
    public IActionResult Create(CreatePaymentRequest request)
    {
        var payment = payments.Create(request);
        if (payment is null)
            return BadRequest(new { message = "Amount must be greater than zero" });
        return CreatedAtAction(nameof(Get), new { id = payment.Id }, payment);
    }

    [HttpPost("{id}/complete")]
    public IActionResult Complete(string id, CompletePaymentRequest request)
    {
        var payment = payments.Complete(id, request);
        return payment is null ? Conflict(new { message = "Payment is not pending or was not found" }) : Ok(payment);
    }

    [HttpPost("{id}/fail")]
    public IActionResult Fail(string id)
    {
        var payment = payments.Fail(id);
        return payment is null ? Conflict(new { message = "Payment is not pending or was not found" }) : Ok(payment);
    }

    [HttpPost("{id}/cancel")]
    public IActionResult Cancel(string id)
    {
        var payment = payments.Cancel(id);
        return payment is null ? Conflict(new { message = "Payment is not pending or was not found" }) : Ok(payment);
    }

    [HttpPost("{id}/refund")]
    public IActionResult Refund(string id, RefundPaymentRequest request)
    {
        var payment = payments.Refund(id, request);
        if (payment is null)
            return Conflict(new { message = "Payment cannot be refunded or refund amount is invalid" });
        return Ok(payment);
    }
}
