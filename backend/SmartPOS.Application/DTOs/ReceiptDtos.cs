namespace SmartPOS.Application.DTOs;

public sealed record StoreInfoDto(string Name, string Address, string Phone);

public sealed record ReceiptDocumentDto(StoreInfoDto Store, ReceiptDto Receipt);

public sealed record ReprintReceiptRequest(string Reason);

public sealed record ReprintLogDto(string Id, string SaleId, string ReceiptNumber, string Reason,
    string AuthorizedBy, DateTimeOffset ReprintedAt);
