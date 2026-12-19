namespace SmartPOS.Application.DTOs;

public sealed record StoreRequest(string Name, string Address, string Phone, bool Active = true);

public sealed record StoreDto(int Id, string Name, string Address, string Phone, bool Active);

public sealed record AssignEmployeeRequest(string UserId);

public sealed record PosTerminalRequest(string Name, string Code, bool Active = true);

public sealed record PosTerminalDto(string Id, int StoreId, string Name, string Code, bool Active);

public sealed record StoreSalesReportDto(int StoreId, string StoreName, int Transactions,
    decimal GrossSales, decimal Refunds, decimal NetRevenue);
