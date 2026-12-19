using Microsoft.EntityFrameworkCore;
using SmartPOS.Application.Interfaces;
using SmartPOS.Domain.Entities;

namespace SmartPOS.Infrastructure.Data;

public sealed class EfPosTransactionRepository(SmartPosDbContext db, IProductRepository products) : IPosTransactionRepository
{
    public async Task<IReadOnlyCollection<Sale>> GetSalesAsync(CancellationToken cancellationToken = default)
    {
        var records = await db.Sales.AsNoTracking().Include(s => s.Lines).Include(s => s.Refunds).ThenInclude(r => r.Lines)
            .ToListAsync(cancellationToken);
        var sales = new List<Sale>();
        foreach (var record in records)
        {
            var sale = await ToDomainSale(record.Id, cancellationToken);
            if (sale is not null) sales.Add(sale);
        }
        return sales;
    }

    public async Task<Sale> GetSaleAsync(string saleId, CancellationToken cancellationToken = default)
        => (await ToDomainSale(saleId, cancellationToken))!;

    public async Task<bool> RecordSaleAsync(Sale sale, CancellationToken cancellationToken = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var existing = await db.Sales.AnyAsync(s => s.ReceiptNumber == sale.ReceiptNumber, cancellationToken);
            if (existing) return false;

            db.Sales.Add(new PersistentSale
            {
                Id = sale.Id,
                ReceiptNumber = sale.ReceiptNumber,
                CompletedAt = sale.CompletedAt,
                PaymentMethod = sale.PaymentMethod,
                CashierName = sale.CashierName,
                StoreId = sale.StoreId,
                Subtotal = sale.Subtotal,
                DiscountAmount = sale.DiscountAmount,
                TaxAmount = sale.TaxAmount,
                Total = sale.Total,
                Status = "Completed",
                Lines = sale.Lines.Select(l => new PersistentSaleLine
                {
                    SaleId = sale.Id,
                    ProductId = l.ProductId,
                    Name = l.Name,
                    Barcode = l.Barcode,
                    UnitPrice = l.UnitPrice,
                    Quantity = l.Quantity
                }).ToList()
            });

            var method = Enum.TryParse<SmartPOS.Domain.Enums.PaymentMethod>(sale.PaymentMethod, true, out var parsedMethod)
                ? parsedMethod.ToString() : SmartPOS.Domain.Enums.PaymentMethod.Cash.ToString();
            db.PaymentTransactions.Add(new PersistentPaymentTransaction
            {
                Id = Guid.NewGuid().ToString("N"),
                SaleId = sale.Id,
                Amount = sale.Total,
                Method = method,
                Status = SmartPOS.Domain.Enums.PaymentStatus.Completed.ToString(),
                CreatedAt = sale.CompletedAt,
                CompletedAt = sale.CompletedAt
            });

            foreach (var line in sale.Lines)
            {
                var balance = await db.InventoryBalances.FindAsync([sale.StoreId, line.ProductId], cancellationToken);
                if (balance is null)
                {
                    var product = await products.GetByIdAsync(line.ProductId, cancellationToken);
                    if (product is null) return false;
                    balance = new PersistentInventoryBalance
                    {
                        StoreId = sale.StoreId,
                        ProductId = line.ProductId,
                        Quantity = product.Stock
                    };
                    db.InventoryBalances.Add(balance);
                }
                if (balance.Quantity < line.Quantity) return false;
                balance.Quantity -= line.Quantity;
                db.InventoryMovements.Add(new PersistentInventoryMovement
                {
                    Id = Guid.NewGuid().ToString("N"),
                    StoreId = sale.StoreId,
                    ProductId = line.ProductId,
                    Type = SmartPOS.Domain.Enums.InventoryMovementType.StockOut.ToString(),
                    QuantityChange = -line.Quantity,
                    QuantityAfter = balance.Quantity,
                    Reference = sale.ReceiptNumber,
                    Note = "Point of sale checkout",
                    CreatedAt = sale.CompletedAt
                });
            }

            db.Payments.Add(new PersistentPayment
            {
                Id = Guid.NewGuid().ToString("N"),
                SaleId = sale.Id,
                Amount = sale.Total,
                Status = "Completed",
                UpdatedAt = DateTimeOffset.UtcNow
            });

            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return true;
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            return false;
        }
    }

    public async Task<Sale> VoidSaleAsync(string saleId, string reason, string processedBy,
        CancellationToken cancellationToken = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var sale = await db.Sales.Include(s => s.Lines).Include(s => s.Refunds).ThenInclude(r => r.Lines)
                .FirstOrDefaultAsync(s => s.Id == saleId, cancellationToken);
            if (sale is null || sale.Status == "Voided") return null!;

            sale.Status = "Voided";
            sale.VoidReason = reason;
            sale.VoidedAt = DateTimeOffset.UtcNow;
            var payment = await db.Payments.FirstOrDefaultAsync(p => p.SaleId == saleId, cancellationToken);
            if (payment is not null) payment.Status = "Refunded";
            var paymentRecord = await db.PaymentTransactions.FirstOrDefaultAsync(p => p.SaleId == saleId, cancellationToken);
            if (paymentRecord is not null) paymentRecord.Status = "Refunded";
            foreach (var line in sale.Lines)
            {
                var balance = await db.InventoryBalances.FindAsync([sale.StoreId, line.ProductId], cancellationToken);
                var quantityAfter = (balance?.Quantity ?? 0) + line.Quantity;
                if (balance is null)
                    db.InventoryBalances.Add(new PersistentInventoryBalance { StoreId = sale.StoreId, ProductId = line.ProductId, Quantity = quantityAfter });
                else
                    balance.Quantity = quantityAfter;
                db.InventoryMovements.Add(new PersistentInventoryMovement
                {
                    Id = Guid.NewGuid().ToString("N"), StoreId = sale.StoreId, ProductId = line.ProductId,
                    Type = SmartPOS.Domain.Enums.InventoryMovementType.StockIn.ToString(),
                    QuantityChange = line.Quantity, QuantityAfter = quantityAfter, Reference = sale.ReceiptNumber,
                    Note = $"Sale void: {reason}", CreatedAt = DateTimeOffset.UtcNow
                });
            }
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return (await ToDomainSale(saleId, cancellationToken))!;
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            return null!;
        }
    }

    public async Task<Sale> RefundSaleAsync(string saleId, decimal amount, string reason, string processedBy,
        IReadOnlyCollection<SaleRefundLine> lines, CancellationToken cancellationToken = default)
    {
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            var sale = await db.Sales.Include(s => s.Lines).Include(s => s.Refunds).ThenInclude(r => r.Lines)
                .FirstOrDefaultAsync(s => s.Id == saleId, cancellationToken);
            if (sale is null || sale.Status == "Voided") return null!;
            var refunded = sale.Refunds.Sum(r => r.Amount);
            if (amount <= 0 || amount > sale.Total - refunded) return null!;

            var refund = new PersistentSaleRefund
            {
                Id = Guid.NewGuid().ToString("N"),
                SaleId = saleId,
                Amount = amount,
                Reason = reason,
                ProcessedBy = processedBy,
                RefundedAt = DateTimeOffset.UtcNow
            };
            foreach (var line in lines)
            {
                if (line.Quantity <= 0) return null!;
                var soldQuantity = sale.Lines.Where(sold => sold.ProductId == line.ProductId).Sum(sold => sold.Quantity);
                var returnedQuantity = sale.Refunds.SelectMany(existing => existing.Lines)
                    .Where(returned => returned.ProductId == line.ProductId).Sum(returned => returned.Quantity);
                if (line.Quantity > soldQuantity - returnedQuantity) return null!;
                refund.Lines.Add(new PersistentSaleRefundLine
                {
                    RefundId = refund.Id,
                    ProductId = line.ProductId,
                    Quantity = line.Quantity
                });
            }
            db.SaleRefunds.Add(refund);

            foreach (var line in lines)
            {
                var balance = await db.InventoryBalances.FindAsync([sale.StoreId, line.ProductId], cancellationToken);
                var quantityAfter = (balance?.Quantity ?? 0) + line.Quantity;
                if (balance is null)
                    db.InventoryBalances.Add(new PersistentInventoryBalance { StoreId = sale.StoreId, ProductId = line.ProductId, Quantity = quantityAfter });
                else
                    balance.Quantity = quantityAfter;
                db.InventoryMovements.Add(new PersistentInventoryMovement
                {
                    Id = Guid.NewGuid().ToString("N"), StoreId = sale.StoreId, ProductId = line.ProductId,
                    Type = SmartPOS.Domain.Enums.InventoryMovementType.StockIn.ToString(),
                    QuantityChange = line.Quantity, QuantityAfter = quantityAfter, Reference = sale.ReceiptNumber,
                    Note = $"Refund restock: {reason}", CreatedAt = DateTimeOffset.UtcNow
                });
            }

            var refundTotal = refunded + amount;
            sale.Status = refundTotal == sale.Total ? "Refunded" : "PartiallyRefunded";
            var payment = await db.Payments.FirstOrDefaultAsync(p => p.SaleId == saleId, cancellationToken);
            if (payment is not null) payment.Status = sale.Status;
            var paymentRecord = await db.PaymentTransactions.Include(p => p.Refunds)
                .FirstOrDefaultAsync(p => p.SaleId == saleId, cancellationToken);
            if (paymentRecord is not null)
            {
                paymentRecord.Status = refundTotal == sale.Total ? "Refunded" : "PartiallyRefunded";
                paymentRecord.Refunds.Add(new PersistentPaymentRefund
                {
                    Id = refund.Id, PaymentId = paymentRecord.Id, Amount = amount,
                    Reason = reason, RefundedAt = refund.RefundedAt
                });
            }
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
            return (await ToDomainSale(saleId, cancellationToken))!;
        }
        catch
        {
            await transaction.RollbackAsync(cancellationToken);
            return null!;
        }
    }

    private async Task<Sale?> ToDomainSale(string saleId, CancellationToken cancellationToken)
    {
        var sale = await db.Sales.AsNoTracking().Include(s => s.Lines).Include(s => s.Refunds).ThenInclude(r => r.Lines)
            .FirstOrDefaultAsync(s => s.Id == saleId, cancellationToken);
        if (sale is null) return null;
        Enum.TryParse<SaleStatus>(sale.Status, out var status);
        return new Sale
        {
            Id = sale.Id,
            ReceiptNumber = sale.ReceiptNumber,
            CompletedAt = sale.CompletedAt,
            PaymentMethod = sale.PaymentMethod,
            CashierName = sale.CashierName,
            StoreId = sale.StoreId,
            Subtotal = sale.Subtotal,
            DiscountAmount = sale.DiscountAmount,
            TaxAmount = sale.TaxAmount,
            Total = sale.Total,
            Status = status,
            VoidReason = sale.VoidReason,
            VoidedAt = sale.VoidedAt,
            Lines = sale.Lines.Select(l => new SaleLine
            {
                ProductId = l.ProductId,
                Name = l.Name,
                Barcode = l.Barcode,
                UnitPrice = l.UnitPrice,
                Quantity = l.Quantity
            }).ToList(),
            Refunds = sale.Refunds.Select(r => new SaleRefund
            {
                Id = r.Id,
                Amount = r.Amount,
                Reason = r.Reason,
                ProcessedBy = r.ProcessedBy,
                RefundedAt = r.RefundedAt,
                Lines = r.Lines.Select(l => new SaleRefundLine { ProductId = l.ProductId, Quantity = l.Quantity }).ToList()
            }).ToList()
        };
    }
}
