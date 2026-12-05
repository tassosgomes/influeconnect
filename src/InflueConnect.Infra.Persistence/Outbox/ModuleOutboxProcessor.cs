using System.Diagnostics;
using System.Diagnostics.CodeAnalysis;
using System.Text.RegularExpressions;
using InflueConnect.Infra.Persistence.Persistence;
using InflueConnect.SharedKernel.Application;
using InflueConnect.SharedKernel.Observability;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Npgsql;

namespace InflueConnect.Infra.Persistence.Outbox;

public sealed partial class ModuleOutboxProcessor<TDbContext>(
    TDbContext dbContext,
    IIntegrationEventDispatcher dispatcher,
    IOptions<OutboxOptions> options,
    ILogger<ModuleOutboxProcessor<TDbContext>> logger) : IModuleOutboxProcessor
    where TDbContext : ModuleDbContext
{
    public string ModuleName => dbContext.Schema;

    public async Task<int> ProcessBatchAsync(CancellationToken cancellationToken)
    {
        var settings = options.Value;
        var schema = ValidateSchemaName(dbContext.Schema);

        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        var sql = $"""
            SELECT id, type, payload, occurred_on, processed_on, attempts, last_error, trace_parent
            FROM "{schema}".outbox_messages
            WHERE processed_on IS NULL AND attempts < @maxAttempts
            ORDER BY id
            LIMIT @batchSize
            FOR UPDATE SKIP LOCKED
            """;

        var maxAttemptsParam = new NpgsqlParameter("maxAttempts", settings.MaxAttempts);
        var batchSizeParam = new NpgsqlParameter("batchSize", settings.BatchSize);

        var messages = await dbContext.OutboxMessages
            .FromSqlRaw(sql, maxAttemptsParam, batchSizeParam)
            .ToListAsync(cancellationToken);

        if (messages.Count == 0)
        {
            await transaction.RollbackAsync(cancellationToken);
            return 0;
        }

        var processedCount = 0;
        var failedCount = 0;

        foreach (var message in messages)
        {
            var succeeded = await DispatchSingleMessageAsync(message, settings.MaxAttempts, cancellationToken);
            if (succeeded)
            {
                processedCount++;
            }
            else
            {
                failedCount++;
            }
        }

        // Never cancel persistence after dispatch, otherwise delivered events would be re-dispatched.
        await dbContext.SaveChangesAsync(CancellationToken.None);
        await transaction.CommitAsync(CancellationToken.None);

        logger.LogInformation(
            "Outbox batch completed for module {Module}: {ProcessedCount} processed, {FailedCount} failed",
            ModuleName,
            processedCount,
            failedCount);

        return processedCount;
    }

    public async Task<int> CleanupProcessedAsync(CancellationToken cancellationToken)
    {
        var cutoff = DateTime.UtcNow.AddDays(-options.Value.RetentionDays);
        return await dbContext.OutboxMessages
            .Where(m => m.ProcessedOn != null && m.ProcessedOn < cutoff)
            .ExecuteDeleteAsync(cancellationToken);
    }

    public async Task<OutboxHealthSnapshot> GetHealthSnapshotAsync(CancellationToken cancellationToken)
    {
        var settings = options.Value;
        var staleCutoff = DateTime.UtcNow.AddMinutes(-settings.StaleWarningMinutes);

        var exhaustedCount = await dbContext.OutboxMessages
            .AsNoTracking()
            .CountAsync(m => m.ProcessedOn == null && m.Attempts >= settings.MaxAttempts, cancellationToken);

        var stalePendingCount = await dbContext.OutboxMessages
            .AsNoTracking()
            .CountAsync(
                m => m.ProcessedOn == null && m.Attempts < settings.MaxAttempts && m.OccurredOn < staleCutoff,
                cancellationToken);

        return new OutboxHealthSnapshot(ModuleName, exhaustedCount, stalePendingCount);
    }

    [SuppressMessage(
        "Design",
        "CA1031:Do not catch general exception types",
        Justification = "Outbox fault isolation must record attempts and last_error per message without aborting the batch.")]
    private async Task<bool> DispatchSingleMessageAsync(
        OutboxMessage message,
        int maxAttempts,
        CancellationToken cancellationToken)
    {
        using var activity = StartLinkedActivity(message);
        try
        {
            await dispatcher.DispatchAsync(message.Type, message.Payload, cancellationToken);
            message.MarkProcessed(DateTime.UtcNow);
            return true;
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception ex)
        {
            message.RecordFailure($"{ex.GetType().Name}: {ex.Message}");

            if (message.Attempts >= maxAttempts)
            {
                logger.LogError(
                    ex,
                    "Outbox message {MessageId} in module {Module} reached max attempts ({Attempts})",
                    message.Id,
                    ModuleName,
                    message.Attempts);
            }
            else
            {
                logger.LogWarning(
                    ex,
                    "Outbox message {MessageId} in module {Module} failed on attempt {Attempts}",
                    message.Id,
                    ModuleName,
                    message.Attempts);
            }

            return false;
        }
    }

    private Activity? StartLinkedActivity(OutboxMessage message)
    {
        ActivityContext parentContext = default;
        if (!string.IsNullOrWhiteSpace(message.TraceParent))
        {
            ActivityContext.TryParse(message.TraceParent, null, out parentContext);
        }

        var activity = InflueConnectTelemetry.ActivitySource.StartActivity(
            $"outbox.dispatch {message.Type}",
            ActivityKind.Consumer,
            parentContext);

        activity?.SetTag("module.name", ModuleName);
        activity?.SetTag("messaging.message.id", message.Id.ToString());
        return activity;
    }

    private static string ValidateSchemaName(string schema)
    {
        if (!SchemaNameRegex().IsMatch(schema))
        {
            throw new InvalidOperationException($"Invalid PostgreSQL schema name '{schema}'.");
        }

        return schema;
    }

    [GeneratedRegex("^[a-z][a-z0-9_]*$", RegexOptions.Compiled)]
    private static partial Regex SchemaNameRegex();
}
