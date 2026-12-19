using Microsoft.EntityFrameworkCore;
using SmartPOS.Application.Interfaces;
using SmartPOS.Domain.Entities;
using SmartPOS.Domain.Enums;

namespace SmartPOS.Infrastructure.Data;

public sealed class EfPaymentRepository(SmartPosDbContext db) : IPaymentRepository
{
    public Payment Add(Payment payment)
    {
        db.PaymentTransactions.Add(ToRecord(payment));
        db.SaveChanges();
        return payment;
    }

    public Payment? Get(string id)
    {
        var record = db.PaymentTransactions.AsNoTracking().Include(p => p.Refunds)
            .FirstOrDefault(p => p.Id == id);
        return record is null ? null : ToDomain(record);
    }

    public Payment? Update(Payment payment)
    {
        var record = db.PaymentTransactions.Include(p => p.Refunds).FirstOrDefault(p => p.Id == payment.Id);
        if (record is null) return null;
        record.SaleId = payment.SaleId;
        record.Amount = payment.Amount;
        record.Method = payment.Method.ToString();
        record.Status = payment.Status.ToString();
        record.ProviderReference = payment.ProviderReference;
        record.CreatedAt = payment.CreatedAt;
        record.CompletedAt = payment.CompletedAt;
        db.PaymentRefunds.RemoveRange(record.Refunds);
        record.Refunds = payment.Refunds.Select(refund => new PersistentPaymentRefund
        {
            Id = refund.Id,
            PaymentId = payment.Id,
            Amount = refund.Amount,
            Reason = refund.Reason,
            RefundedAt = refund.RefundedAt
        }).ToList();
        db.SaveChanges();
        return payment;
    }

    public IReadOnlyCollection<Payment> GetAll()
        => db.PaymentTransactions.AsNoTracking().Include(p => p.Refunds)
            .ToList().OrderByDescending(p => p.CreatedAt).Select(ToDomain).ToList();

    internal static PersistentPaymentTransaction ToRecord(Payment payment) => new()
    {
        Id = payment.Id,
        SaleId = payment.SaleId,
        Amount = payment.Amount,
        Method = payment.Method.ToString(),
        Status = payment.Status.ToString(),
        ProviderReference = payment.ProviderReference,
        CreatedAt = payment.CreatedAt,
        CompletedAt = payment.CompletedAt,
        Refunds = payment.Refunds.Select(refund => new PersistentPaymentRefund
        {
            Id = refund.Id,
            PaymentId = payment.Id,
            Amount = refund.Amount,
            Reason = refund.Reason,
            RefundedAt = refund.RefundedAt
        }).ToList()
    };

    internal static Payment ToDomain(PersistentPaymentTransaction record)
    {
        Enum.TryParse<PaymentMethod>(record.Method, true, out var method);
        Enum.TryParse<PaymentStatus>(record.Status, true, out var status);
        return new Payment
        {
            Id = record.Id,
            SaleId = record.SaleId,
            Amount = record.Amount,
            Method = method,
            Status = status,
            ProviderReference = record.ProviderReference,
            CreatedAt = record.CreatedAt,
            CompletedAt = record.CompletedAt,
            Refunds = record.Refunds.Select(refund => new PaymentRefund
            {
                Id = refund.Id,
                Amount = refund.Amount,
                Reason = refund.Reason,
                RefundedAt = refund.RefundedAt
            }).ToList()
        };
    }
}
