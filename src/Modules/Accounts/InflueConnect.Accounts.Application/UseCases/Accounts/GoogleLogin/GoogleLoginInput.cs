namespace InflueConnect.Accounts.Application.UseCases.Accounts.GoogleLogin;

public sealed record GoogleLoginInput(string? IdToken, GoogleSignup? Signup);
