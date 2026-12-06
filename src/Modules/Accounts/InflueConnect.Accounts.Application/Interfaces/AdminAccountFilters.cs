namespace InflueConnect.Accounts.Application.Interfaces;

public sealed record AdminAccountFilters(int Page, int Size, string? Role, string? Status, string? Email);
