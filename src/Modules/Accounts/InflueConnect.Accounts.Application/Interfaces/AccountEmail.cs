namespace InflueConnect.Accounts.Application.Interfaces;

public sealed record AccountEmail(Guid EventId, string Recipient, string Subject, string Text, Guid? TokenId = null);
