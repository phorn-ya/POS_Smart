using SmartPOS.Application.DTOs;
using SmartPOS.Application.Interfaces;
using SmartPOS.Domain.Entities;
using SmartPOS.Domain.Enums;

namespace SmartPOS.Application.Services;

public sealed class PaymentService(IPaymentRepository repository)
{
    public PaymentDto? Create(CreatePaymentRequest request)
    {
        if (request.Amount <= 0) return null;
        if (request.Method == PaymentMethod.Cash)
        {
            var cash = repository.Add(new Payment
            {
                SaleId = request.SaleId,
                Amount = request.Amount,
                Method = PaymentMethod.Cash,
                Status = PaymentStatus.Completed,
                CreatedAt = DateTimeOffset.UtcNow,
                CompletedAt = DateTimeOffset.UtcNow
            });
            return ToDto(cash);
        }

        var simulated = repository.Add(new Payment
        {
            SaleId = request.SaleId,
            Amount = request.Amount,
            Method = request.Method,
            Status = PaymentStatus.Pending,
            ProviderReference = $"SIM-{Guid.NewGuid().ToString("N")[..12].ToUpperInvariant()}",
            CreatedAt = DateTimeOffset.UtcNow
        });
        return ToDto(simulated);
    }

    public PaymentDto? Complete(string id, CompletePaymentRequest request)
    {
        var payment = repository.Get(id);
        if (payment is null || payment.Status != PaymentStatus.Pending) return null;
        var updated = repository.Update(payment with
        {
            Status = PaymentStatus.Completed,
            ProviderReference = request.ProviderReference ?? payment.ProviderReference,
            CompletedAt = DateTimeOffset.UtcNow
        });
        return updated is null ? null : ToDto(updated);
    }

    public PaymentDto? Fail(string id)
    {
        var payment = repository.Get(id);
        if (payment is null || payment.Status != PaymentStatus.Pending) return null;
        var updated = repository.Update(payment with { Status = PaymentStatus.Failed });
        return updated is null ? null : ToDto(updated);
    }

    public PaymentDto? Cancel(string id)
    {
        var payment = repository.Get(id);
        if (payment is null || payment.Status != PaymentStatus.Pending) return null;
        var updated = repository.Update(payment with { Status = PaymentStatus.Cancelled });
        return updated is null ? null : ToDto(updated);
    }

    public PaymentDto? Refund(string id, RefundPaymentRequest request)
    {
        if (request.Amount <= 0) return null;
        var payment = repository.Get(id);
        if (payment is null || payment.Status is not (PaymentStatus.Completed or PaymentStatus.PartiallyRefunded))
            return null;

        var refunded = payment.Refunds.Sum(r => r.Amount);
        if (request.Amount > payment.Amount - refunded) return null;

        var refund = new PaymentRefund
        {
            Amount = request.Amount,
            Reason = request.Reason?.Trim(),
            RefundedAt = DateTimeOffset.UtcNow
        };
        var refundTotal = refunded + request.Amount;
        var status = refundTotal == payment.Amount
            ? PaymentStatus.Refunded
            : PaymentStatus.PartiallyRefunded;
        var refunds = payment.Refunds.Append(refund).ToList();
        var updated = repository.Update(payment with { Status = status, Refunds = refunds });
        return updated is null ? null : ToDto(updated);
    }

    public PaymentDto? Get(string id)
    {
        var payment = repository.Get(id);
        return payment is null ? null : ToDto(payment);
    }

    public IReadOnlyCollection<PaymentDto> GetAll(PaymentStatus? status = null, PaymentMethod? method = null)
    {
        IEnumerable<Payment> payments = repository.GetAll();
        if (status.HasValue) payments = payments.Where(p => p.Status == status.Value);
        if (method.HasValue) payments = payments.Where(p => p.Method == method.Value);
        return payments.OrderByDescending(p => p.CreatedAt).Select(ToDto).ToList();
    }

    private static PaymentDto ToDto(Payment payment)
    {
        var refunded = payment.Refunds.Sum(r => r.Amount);
        var refunds = payment.Refunds
            .Select(r => new PaymentRefundDto(r.Id, r.Amount, r.Reason, r.RefundedAt))
            .ToList();
        return new PaymentDto(payment.Id, payment.SaleId, payment.Amount, payment.Method, payment.Status,
            payment.ProviderReference, payment.CreatedAt, payment.CompletedAt, refunded, refunds);
    }
}
