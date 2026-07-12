using System.Text.Json;
using MediatR;
using Microsoft.EntityFrameworkCore;
using TheraFlow.Api.Data;
using TheraFlow.Shared.Events;
using TheraFlow.Shared.Outbox;

namespace TheraFlow.Api.BackgroundServices;

/// <summary>
/// Polls <c>shared.outbox_messages</c> for unprocessed rows and relays them to MediatR. This is
/// what turns an outbox write (durable, transactional, but inert on its own) into an actual
/// in-process event publish that Notifications/Audit/Billing handlers can react to.
/// </summary>
public class OutboxDispatcherService(
    IServiceScopeFactory scopeFactory,
    DomainEventTypeCatalog typeCatalog,
    ILogger<OutboxDispatcherService> logger) : BackgroundService
{
    private static readonly TimeSpan PollInterval = TimeSpan.FromSeconds(5);
    private const int BatchSize = 20;

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        using var timer = new PeriodicTimer(PollInterval);

        do
        {
            try
            {
                await DispatchPendingAsync(stoppingToken);
            }
            catch (Exception ex) when (ex is not OperationCanceledException)
            {
                logger.LogError(ex, "Outbox dispatch tick failed; will retry on the next poll.");
            }
        } while (await timer.WaitForNextTickAsync(stoppingToken));
    }

    private async Task DispatchPendingAsync(CancellationToken cancellationToken)
    {
        using var scope = scopeFactory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        var mediator = scope.ServiceProvider.GetRequiredService<IMediator>();

        var batch = await db.OutboxMessages
            .Where(m => m.ProcessedAt == null)
            .OrderBy(m => m.OccurredAt)
            .Take(BatchSize)
            .ToListAsync(cancellationToken);

        foreach (var message in batch)
        {
            try
            {
                var eventType = typeCatalog.Resolve(message.Type);
                var domainEvent = (IDomainEvent)JsonSerializer.Deserialize(message.Payload, eventType)!;

                await mediator.Publish(domainEvent, cancellationToken);

                message.ProcessedAt = DateTimeOffset.UtcNow;
                await db.SaveChangesAsync(cancellationToken);
            }
            catch (Exception ex)
            {
                // Leave ProcessedAt null so this message is retried on the next poll. A poison
                // message will retry forever in this simple implementation — a dead-letter/retry
                // limit is a reasonable next step but out of scope for this portfolio pass.
                logger.LogError(ex, "Failed to dispatch outbox message {MessageId} ({Type}).", message.Id, message.Type);
            }
        }
    }
}
