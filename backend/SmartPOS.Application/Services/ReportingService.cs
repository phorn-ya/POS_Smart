using SmartPOS.Application.DTOs;
using SmartPOS.Application.Interfaces;
using SmartPOS.Domain.Entities;

namespace SmartPOS.Application.Services;

public sealed class ReportingService(IPosTransactionRepository transactions,
    IInventoryRepository inventory, IProductRepository products)
{
    public async Task<SalesReportDto> RevenueAsync(DateTimeOffset from, DateTimeOffset to,
        CancellationToken cancellationToken = default)
    {
        var sales = (await transactions.GetSalesAsync(cancellationToken))
            .Where(s => s.CompletedAt >= from && s.CompletedAt <= to)
            .Where(s => s.Status != SaleStatus.Voided).ToList();
        var gross = sales.Sum(s => s.Total);
        var refunds = sales.Sum(s => s.Refunds.Sum(r => r.Amount));
        return new SalesReportDto(from, to, sales.Count, gross, refunds, gross - refunds);
    }

    public async Task<IReadOnlyCollection<BestSellingProductDto>> BestSellingAsync(
        DateTimeOffset? from, DateTimeOffset? to, int limit = 10,
        CancellationToken cancellationToken = default)
    {
        var sales = (await transactions.GetSalesAsync(cancellationToken))
            .Where(s => s.Status != SaleStatus.Voided)
            .Where(s => !from.HasValue || s.CompletedAt >= from.Value)
            .Where(s => !to.HasValue || s.CompletedAt <= to.Value)
            .ToList();

        var grouped = sales.SelectMany(s => s.Lines)
            .GroupBy(l => l.ProductId)
            .Select(group =>
            {
                var quantity = group.Sum(l => l.Quantity);
                var revenue = group.Sum(l => l.UnitPrice * l.Quantity);
                return new { ProductId = group.Key, Quantity = quantity, Revenue = revenue };
            })
            .OrderByDescending(x => x.Quantity).ThenByDescending(x => x.Revenue)
            .Take(Math.Clamp(limit, 1, 100)).ToList();

        var result = new List<BestSellingProductDto>();
        foreach (var item in grouped)
        {
            var product = await products.GetByIdAsync(item.ProductId, cancellationToken);
            result.Add(new BestSellingProductDto(item.ProductId,
                product?.Name ?? $"Product {item.ProductId}", item.Quantity, item.Revenue));
        }
        return result;
    }

    public async Task<IReadOnlyCollection<LowStockProductDto>> LowStockAsync(
        int? storeId, CancellationToken cancellationToken = default)
    {
        var stores = inventory.GetStores().ToDictionary(s => s.Id);
        var balances = inventory.GetBalances(storeId, null).Where(b => b.Quantity <= b.LowStockThreshold).ToList();
        var result = new List<LowStockProductDto>();
        foreach (var balance in balances)
        {
            var product = await products.GetByIdAsync(balance.ProductId, cancellationToken);
            if (stores.TryGetValue(balance.StoreId, out var store))
                result.Add(new LowStockProductDto(balance.StoreId, store.Name, balance.ProductId,
                    product?.Name ?? $"Product {balance.ProductId}", balance.Quantity,
                    balance.LowStockThreshold));
        }
        return result;
    }

    public async Task<IReadOnlyCollection<CashierPerformanceDto>> CashierPerformanceAsync(
        DateTimeOffset? from, DateTimeOffset? to, CancellationToken cancellationToken = default)
    {
        var sales = (await transactions.GetSalesAsync(cancellationToken))
            .Where(s => s.Status != SaleStatus.Voided)
            .Where(s => !from.HasValue || s.CompletedAt >= from.Value)
            .Where(s => !to.HasValue || s.CompletedAt <= to.Value)
            .ToList();

        return sales.GroupBy(s => string.IsNullOrWhiteSpace(s.CashierName) ? "Unknown" : s.CashierName)
            .Select(group =>
            {
                var revenue = group.Sum(s => s.Total - s.Refunds.Sum(r => r.Amount));
                var transactionsCount = group.Count();
                return new CashierPerformanceDto(group.Key, transactionsCount,
                    revenue, transactionsCount == 0 ? 0 : revenue / transactionsCount);
            })
            .OrderByDescending(x => x.Revenue).ToList();
    }

    public async Task<DashboardReportDto> DashboardAsync(DateTimeOffset? at,
        CancellationToken cancellationToken = default)
    {
        var now = at ?? DateTimeOffset.UtcNow;
        var todayStart = new DateTimeOffset(now.Year, now.Month, now.Day, 0, 0, 0, now.Offset);
        var today = await RevenueAsync(todayStart, todayStart.AddDays(1).AddTicks(-1), cancellationToken);

        var daysSinceMonday = ((int)now.DayOfWeek - (int)DayOfWeek.Monday + 7) % 7;
        var weekStart = new DateTimeOffset(now.AddDays(-daysSinceMonday).Year,
            now.AddDays(-daysSinceMonday).Month, now.AddDays(-daysSinceMonday).Day, 0, 0, 0, now.Offset);
        var week = await RevenueAsync(weekStart, weekStart.AddDays(7).AddTicks(-1), cancellationToken);

        var monthStart = new DateTimeOffset(now.Year, now.Month, 1, 0, 0, 0, now.Offset);
        var month = await RevenueAsync(monthStart, monthStart.AddMonths(1).AddTicks(-1), cancellationToken);

        var allSales = await transactions.GetSalesAsync(cancellationToken);
        var bestSelling = await BestSellingAsync(monthStart, monthStart.AddMonths(1).AddTicks(-1), 10, cancellationToken);
        var lowStock = await LowStockAsync(null, cancellationToken);
        var cashierPerformance = await CashierPerformanceAsync(monthStart,
            monthStart.AddMonths(1).AddTicks(-1), cancellationToken);

        return new DashboardReportDto(today, week, month,
            allSales.Count(s => s.Status != SaleStatus.Voided), bestSelling, lowStock, cashierPerformance);
    }
}
