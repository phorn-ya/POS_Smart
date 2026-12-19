using System.Text;
using SmartPOS.Application.DTOs;
using SmartPOS.Application.Interfaces;
using SmartPOS.Domain.Entities;

namespace SmartPOS.Application.Services;

public sealed class ReceiptService(IPosTransactionRepository transactions, IReceiptReprintRepository reprints,
    StoreInfoDto store)
{
    public async Task<ReceiptDocumentDto?> GetDocumentAsync(string saleId, CancellationToken cancellationToken = default)
    {
        var sale = await transactions.GetSaleAsync(saleId, cancellationToken);
        return sale is null ? null : new ReceiptDocumentDto(store, CheckoutSaleToDto(sale));
    }

    public async Task<string> RenderTextAsync(string saleId, CancellationToken cancellationToken = default)
    {
        var document = await GetDocumentAsync(saleId, cancellationToken);
        if (document is null) return string.Empty;
        var r = document.Receipt;
        var text = new StringBuilder();
        text.AppendLine(document.Store.Name);
        text.AppendLine(document.Store.Address);
        text.AppendLine(document.Store.Phone);
        text.AppendLine("--------------------------------");
        text.AppendLine($"Receipt: {r.ReceiptNumber}");
        text.AppendLine($"Date: {r.CompletedAt:yyyy-MM-dd HH:mm:ss zzz}");
        text.AppendLine($"Cashier: {r.CashierName}");
        text.AppendLine($"Payment: {r.PaymentMethod}");
        text.AppendLine("--------------------------------");
        foreach (var item in r.Items)
            text.AppendLine($"{item.Name} x{item.Quantity}  {item.UnitPrice:N2}  {item.LineTotal:N2}");
        text.AppendLine("--------------------------------");
        text.AppendLine($"Subtotal: {r.Subtotal:N2}");
        text.AppendLine($"Discount: {r.DiscountAmount:N2}");
        text.AppendLine($"Tax: {r.TaxAmount:N2}");
        text.AppendLine($"TOTAL: {r.Total:N2}");
        return text.ToString();
    }

    public async Task<string> RenderHtmlAsync(string saleId, CancellationToken cancellationToken = default)
    {
        var document = await GetDocumentAsync(saleId, cancellationToken);
        if (document is null) return string.Empty;
        var r = document.Receipt;
        var lines = string.Join("", r.Items.Select(i =>
            $"<tr><td>{Escape(i.Name)} x{i.Quantity}</td><td>{i.LineTotal:N2}</td></tr>"));
        return $"<!doctype html><html><head><meta charset=\"utf-8\"><title>{Escape(r.ReceiptNumber)}</title>" +
               "<style>body{font-family:monospace;width:300px}table{width:100%}td:last-child{text-align:right}.total{font-weight:bold}</style></head><body>" +
               $"<h2>{Escape(document.Store.Name)}</h2><div>{Escape(document.Store.Address)}</div><div>{Escape(document.Store.Phone)}</div>" +
               $"<hr><div>Receipt: {Escape(r.ReceiptNumber)}</div><div>{r.CompletedAt:yyyy-MM-dd HH:mm:ss zzz}</div>" +
               $"<div>Cashier: {Escape(r.CashierName)}</div><div>Payment: {Escape(r.PaymentMethod)}</div><hr>" +
               $"<table>{lines}</table><hr><div>Subtotal: {r.Subtotal:N2}</div><div>Discount: {r.DiscountAmount:N2}</div>" +
               $"<div>Tax: {r.TaxAmount:N2}</div><div class=\"total\">TOTAL: {r.Total:N2}</div></body></html>";
    }

    public async Task<ReprintLogDto?> LogReprintAsync(string saleId, string reason, string authorizedBy,
        CancellationToken cancellationToken = default)
    {
        var sale = await transactions.GetSaleAsync(saleId, cancellationToken);
        if (sale is null) return null;
        var reprint = reprints.Add(new ReceiptReprint
        {
            SaleId = sale.Id,
            ReceiptNumber = sale.ReceiptNumber,
            Reason = reason.Trim(),
            AuthorizedBy = authorizedBy.Trim(),
            ReprintedAt = DateTimeOffset.UtcNow
        });
        return new ReprintLogDto(reprint.Id, reprint.SaleId, reprint.ReceiptNumber,
            reprint.Reason, reprint.AuthorizedBy, reprint.ReprintedAt);
    }

    public IReadOnlyCollection<ReprintLogDto> GetReprints()
        => reprints.GetAll().OrderByDescending(r => r.ReprintedAt)
            .Select(r => new ReprintLogDto(r.Id, r.SaleId, r.ReceiptNumber, r.Reason,
                r.AuthorizedBy, r.ReprintedAt)).ToList();

    private static ReceiptDto CheckoutSaleToDto(Sale sale) => new(
        sale.Id, sale.ReceiptNumber, sale.CompletedAt, sale.PaymentMethod, sale.CashierName,
        sale.Lines.Select(l => new ReceiptLineDto(l.ProductId, l.Name, l.Barcode, l.UnitPrice,
            l.Quantity, l.UnitPrice * l.Quantity)).ToList(),
        sale.Subtotal, sale.DiscountAmount, sale.TaxAmount, sale.Total);

    private static string Escape(string value) =>
        value.Replace("&", "&amp;", StringComparison.Ordinal).Replace("<", "&lt;", StringComparison.Ordinal)
            .Replace(">", "&gt;", StringComparison.Ordinal).Replace("\"", "&quot;", StringComparison.Ordinal);
}
