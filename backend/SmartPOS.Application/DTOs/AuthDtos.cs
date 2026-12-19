using SmartPOS.Domain.Enums;

namespace SmartPOS.Application.DTOs;

public sealed record LoginRequest(string Username, string Password);

public sealed record LoginResponse(string Token, UserDto User);

public sealed record UserDto(string Id, string Username, string DisplayName, UserRole Role, bool Active);

public sealed record UserWriteRequest(string Username, string DisplayName, UserRole Role, bool Active, string? Password = null);
