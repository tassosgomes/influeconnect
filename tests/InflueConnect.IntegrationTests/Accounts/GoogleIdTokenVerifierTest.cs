using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Security.Cryptography;
using AwesomeAssertions;
using InflueConnect.Accounts.Application.Interfaces;
using InflueConnect.Accounts.Infra.Google.Validation;
using InflueConnect.Tests.Common;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace InflueConnect.IntegrationTests.Accounts;

[Trait("Integration", "Accounts - Google")]
public sealed class GoogleIdTokenVerifierTest
{
    private const string Discovery = "https://accounts.google.com/.well-known/openid-configuration";
    private const string Jwks = "https://www.googleapis.com/oauth2/v3/certs";
    private const string Issuer = "https://accounts.google.com";
    private const string WebAudience = "test-web.apps.googleusercontent.com";
    private const string AnotherAudience = "test-other.apps.googleusercontent.com";
    private const string Email = "creator@example.test";
    private const string Subject = "google-user-id";
    private const string KeyId = "test-key";

    [Fact(DisplayName = nameof(RealHostVerifiesGoogleTokensWithControlledDiscoveryAndSigningKeys))]
    public async Task RealHostVerifiesGoogleTokensWithControlledDiscoveryAndSigningKeys()
    {
        var cancellation = TestContext.Current.CancellationToken;
        using var rsa = RSA.Create(2048);
        using var wrongRsa = RSA.Create(2048);
        var key = new RsaSecurityKey(rsa) { KeyId = KeyId };
        var wrongKey = new RsaSecurityKey(wrongRsa) { KeyId = KeyId };
        var requests = new List<string>();
        using var outgoing = new RecordingHttpMessageHandler(request =>
        {
            var uri = request.RequestUri!.AbsoluteUri;
            requests.Add(uri);
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = uri switch
                {
                    Discovery => JsonContent.Create(new { issuer = Issuer, jwks_uri = Jwks }),
                    Jwks => JsonContent.Create(new { keys = new[] { ExportKey(rsa) } }),
                    _ => throw new InvalidOperationException("Unexpected discovery request.")
                }
            };
        });

        await using var host = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            builder.UseTestStorage();
            builder.UseSetting("ConnectionStrings:DefaultConnection",
                "Host=localhost;Database=google_verifier_test;Username=test;Password=test");
            builder.UseSetting("Auth:Jwt:SigningKey", "test-only-signing-key-for-google-verifier");
            builder.UseSetting("Google:ClientIds", $"{WebAudience}, {AnotherAudience}");
            builder.ConfigureTestServices(services =>
                services.AddHttpClient(GoogleDocumentRetriever.ClientName)
                    .ConfigurePrimaryHttpMessageHandler(() => outgoing));
        });

        using var http = host.CreateClient();
        using var alive = await http.GetAsync("/health/live", cancellation);
        alive.StatusCode.Should().Be(HttpStatusCode.OK);

        var verifier = host.Services.GetRequiredService<IGoogleIdTokenVerifier>();
        verifier.Should().BeOfType<GoogleIdTokenVerifier>();
        var now = DateTime.UtcNow;
        var valid = CreateToken(key, Issuer, WebAudience, now.AddMinutes(10));
        var identity = await verifier.VerifyAsync(valid, cancellation);
        identity.Should().Be(new VerifiedGoogleIdentity(Subject, Email, "Criadora Google"));

        var withLegacyIssuer = CreateToken(key, "accounts.google.com", AnotherAudience, now.AddMinutes(10));
        (await verifier.VerifyAsync(withLegacyIssuer, cancellation)).Should().Be(identity);

        var rejected = new[]
        {
            CreateToken(key, Issuer, "other-client", now.AddMinutes(10)),
            CreateToken(key, Issuer, WebAudience + "/", now.AddMinutes(10)),
            CreateToken(key, Issuer, WebAudience, now.AddSeconds(-10)),
            CreateToken(key, "https://untrusted.example.test", WebAudience, now.AddMinutes(10)),
            CreateToken(key, Issuer, WebAudience, now.AddMinutes(10), emailVerified: false),
            CreateToken(wrongKey, Issuer, WebAudience, now.AddMinutes(10)),
            "invalid-token"
        };

        foreach (var token in rejected)
        {
            using var response = await http.PostAsJsonAsync("/api/v1/auth/google-login", new { idToken = token }, cancellation);
            response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
            var problem = await response.Content.ReadFromJsonAsync<System.Text.Json.JsonElement>(cancellation);
            problem.GetProperty("code").GetString().Should().Be("ACCOUNTS_GOOGLE_TOKEN_INVALID");
        }

        requests.Should().Equal(Discovery, Jwks);
    }

    private static string CreateToken(
        RsaSecurityKey key, string issuer, string audience, DateTime expiresAt, bool emailVerified = true)
    {
        var claims = new[]
        {
            new Claim("sub", Subject),
            new Claim("email", Email),
            new Claim("email_verified", emailVerified ? "true" : "false", ClaimValueTypes.Boolean),
            new Claim("name", "Criadora Google"),
        };
        var token = new JwtSecurityToken(issuer, audience, claims, expiresAt.AddHours(-1), expiresAt,
            new SigningCredentials(key, SecurityAlgorithms.RsaSha256));
        return new JwtSecurityTokenHandler().WriteToken(token);
    }

    private static object ExportKey(RSA rsa)
    {
        var key = rsa.ExportParameters(false);
        return new
        {
            kty = "RSA",
            alg = "RS256",
            use = "sig",
            kid = KeyId,
            n = Base64UrlEncoder.Encode(key.Modulus),
            e = Base64UrlEncoder.Encode(key.Exponent),
        };
    }
}
