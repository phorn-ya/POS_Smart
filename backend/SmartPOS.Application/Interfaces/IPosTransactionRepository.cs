using SmartPOS.Domain.Entities;

namespace SmartPOS.Application.Interfaces;

public interface IPosTransactionRepository
{
    Task<bool> RecordSaleAsync(Sale sale, CancellationToken cancellationToken = default);
    Task<IReadOnlyCollection<Sale>> GetSalesAsync(CancellationToken cancellationToken = default);
    Task<Sale> GetSaleAsync(string saleId, CancellationToken cancellationToken = default);
    Task<Sale> VoidSaleAsync(string saleId, string reason, string processedBy,
        CancellationToken cancellationToken = default);
    Task<Sale> RefundSaleAsync(string saleId, decimal amount, string reason, string processedBy,
        IReadOnlyCollection<SaleRefundLine> lines, CancellationToken cancellationToken = default);
}
