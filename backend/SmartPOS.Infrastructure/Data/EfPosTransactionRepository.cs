using Microsoft.EntityFrameworkCore;
using SmartPOS.Application.Interfaces;
using SmartPOS.Domain.Entities;

namespace SmartPOS.Infrastructure.Data;

public sealed class EfPosTransactionRepository(SmartPosDbContext db, IProductRepository products) : IPosTransactionRepository
{
    public async Task<IReadOnlyCollection<Sale>> GetSalesAsync(CancellationToken cancellationToken = default)
    {
        var records = await db.Sales.AsNoTracking().Include(s => s.Lines).Include(s => s.Refunds)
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

            foreach (var line in sale.Lines)
            {
                var balance = await db.InventoryBalances.FindAsync([1, line.ProductId], cancellationToken);
                if (balance is null)
                {
                    var product = await products.GetByIdAsync(line.ProductId, cancellationToken);
                    if (product is null) return false;
                    balance = new PersistentInventoryBalance
                    {
                        StoreId = 1,
                        ProductId = line.ProductId,
                        Quantity = product.Stock
                    };
                    db.InventoryBalances.Add(balance);
                }
                if (balance.Quantity < line.Quantity) return false;
                balance.Quantity -= line.Quantity;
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
            var sale = await db.Sales.Include(s => s.Lines).Include(s => s.Refunds)
                .FirstOrDefaultAsync(s => s.Id == saleId, cancellationToken);
            if (sale is null || sale.Status == "Voided") return null!;

            sale.Status = "Voided";
            sale.VoidReason = reason;
            sale.VoidedAt = DateTimeOffset.UtcNow;
            foreach (var line in sale.Lines)
            {
                var balance = await db.InventoryBalances.FindAsync([1, line.ProductId], cancellationToken);
                if (balance is null)
                    db.InventoryBalances.Add(new PersistentInventoryBalance { StoreId = 1, ProductId = line.ProductId, Quantity = line.Quantity });
                else
                    balance.Quantity += line.Quantity;
            }
            var payment = await db.Payments.FirstOrDefaultAsync(p => p.SaleId == saleId, cancellationToken);
            if (payment is not null) payment.Status = "Refunded";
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
            var sale = await db.Sales.Include(s => s.Lines).Include(s => s.Refunds)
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
            db.SaleRefunds.Add(refund);

            foreach (var line in lines)
            {
                var balance = await db.InventoryBalances.FindAsync([1, line.ProductId], cancellationToken);
                if (balance is null)
                    db.InventoryBalances.Add(new PersistentInventoryBalance { StoreId = 1, ProductId = line.ProductId, Quantity = line.Quantity });
                else
                    balance.Quantity += line.Quantity;
            }

            var refundTotal = refunded + amount;
            sale.Status = refundTotal == sale.Total ? "Refunded" : "PartiallyRefunded";
            var payment = await db.Payments.FirstOrDefaultAsync(p => p.SaleId == saleId, cancellationToken);
            if (payment is not null) payment.Status = sale.Status;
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
        var sale = await db.Sales.AsNoTracking().Include(s => s.Lines).Include(s => s.Refunds)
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
                RefundedAt = r.RefundedAt
            }).ToList()
        };
    }
}
