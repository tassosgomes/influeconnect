namespace InflueConnect.Accounts.Application.UseCases.Accounts.ResetPassword;

public sealed record ResetPasswordInput(string? Token, string? NewPassword);
