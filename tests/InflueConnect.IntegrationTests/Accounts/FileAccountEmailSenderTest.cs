using AwesomeAssertions;
using InflueConnect.Accounts.Application.Interfaces;
using InflueConnect.Accounts.Infra.Email.Delivery;
using InflueConnect.Accounts.Infra.Email.Options;
using Microsoft.Extensions.Options;
using Xunit;

namespace InflueConnect.IntegrationTests.Accounts;

public sealed class FileAccountEmailSenderTest : IDisposable
{
    private readonly string _outboxDirectory = Path.Combine(
        Path.GetTempPath(), $"influeconnect-file-email-{Guid.CreateVersion7():N}");

    [Fact(DisplayName = nameof(WritesEmlFileWithExpectedHeadersAndBody))]
    [Trait("Integration", "Accounts - Email")]
    public async Task WritesEmlFileWithExpectedHeadersAndBody()
    {
        var sender = new FileAccountEmailSender(Options.Create(new EmailOptions
        {
            Mode = "file",
            From = "InflueConnect <dev@influeconnect.test>",
            OutboxPath = _outboxDirectory
        }));

        var eventId = Guid.CreateVersion7();
        var email = new AccountEmail(
            eventId,
            "creator@example.test",
            "Confirme seu e-mail na InflueConnect",
            "Abra o link: http://localhost:3000/confirmar-email?token=test-token",
            Guid.CreateVersion7());

        await sender.SendAsync(email, TestContext.Current.CancellationToken);

        var expectedPath = Path.Combine(_outboxDirectory, $"{eventId:N}.eml");
        File.Exists(expectedPath).Should().BeTrue();
        Directory.GetFiles(_outboxDirectory, "*.tmp").Should().BeEmpty();

        var content = await File.ReadAllTextAsync(expectedPath, TestContext.Current.CancellationToken);
        content.Should().Contain("From: InflueConnect <dev@influeconnect.test>\n");
        content.Should().Contain("To: creator@example.test\n");
        content.Should().Contain("Subject: Confirme seu e-mail na InflueConnect\n\n");
        content.Should().Contain("http://localhost:3000/confirmar-email?token=test-token");
    }

    [Fact(DisplayName = nameof(OverwritesExistingFileIdempotentlyForSameEvent))]
    [Trait("Integration", "Accounts - Email")]
    public async Task OverwritesExistingFileIdempotentlyForSameEvent()
    {
        var sender = new FileAccountEmailSender(Options.Create(new EmailOptions
        {
            Mode = "file",
            From = "InflueConnect <dev@influeconnect.test>",
            OutboxPath = _outboxDirectory
        }));

        var eventId = Guid.CreateVersion7();
        var first = new AccountEmail(eventId, "creator@example.test", "First", "Body 1");
        var second = new AccountEmail(eventId, "creator@example.test", "Second", "Body 2");

        await sender.SendAsync(first, TestContext.Current.CancellationToken);
        await sender.SendAsync(second, TestContext.Current.CancellationToken);

        var files = Directory.GetFiles(_outboxDirectory);
        files.Should().ContainSingle();
        var content = await File.ReadAllTextAsync(files[0], TestContext.Current.CancellationToken);
        content.Should().Contain("Subject: Second\n\nBody 2");
    }

    public void Dispose()
    {
        if (Directory.Exists(_outboxDirectory))
        {
            Directory.Delete(_outboxDirectory, recursive: true);
        }
    }
}
