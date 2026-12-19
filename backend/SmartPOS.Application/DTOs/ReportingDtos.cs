namespace SmartPOS.Application.DTOs;

public sealed record SalesReportDto(DateTimeOffset From, DateTimeOffset To, int Transactions,
    decimal GrossSales, decimal Refunds, decimal NetRevenue);

public sealed record BestSellingProductDto(int ProductId, string ProductName, int QuantitySold,
    decimal Revenue);

public sealed record LowStockProductDto(int StoreId, string StoreName, int ProductId,
    string ProductName, int Quantity, int LowStockThreshold);

public sealed record CashierPerformanceDto(string CashierName, int Transactions,
    decimal Revenue, decimal AverageSale);

public sealed record DashboardReportDto(SalesReportDto Today, SalesReportDto Week,
    SalesReportDto Month, int TotalTransactions, IReadOnlyCollection<BestSellingProductDto> BestSellingProducts,
    IReadOnlyCollection<LowStockProductDto> LowStockProducts,
    IReadOnlyCollection<CashierPerformanceDto> CashierPerformance);
