using Keystone.Api.Data;
using Microsoft.EntityFrameworkCore;

namespace Keystone.Api.Infrastructure.Background;

public sealed class OutboxProcessor : IOutboxProcessor
{
    private readonly AppDbContext _dbContext;
    private readonly ILogger<OutboxProcessor> _logger;
    private readonly AppSettings _settings;

    public OutboxProcessor(AppDbContext dbContext, ILogger<OutboxProcessor> logger, AppSettings settings)
    {
        _dbContext = dbContext;
        _logger = logger;
        _settings = settings;
    }

    public async Task ProcessOnceAsync(CancellationToken cancellationToken)
    {
        var batchSize = Math.Max(1, _settings.Outbox.BatchSize);
        var pending = await _dbContext.OutboxEvents
            .Where(e => e.ProcessedAt == null)
            .OrderBy(e => e.Id)
            .Take(batchSize)
            .ToListAsync(cancellationToken);

        var now = DateTimeOffset.UtcNow;
        foreach (var evt in pending)
        {
            try
            {
                _logger.LogInformation("Processing outbox event {OutboxEventId} {OutboxEventType}", evt.Id, evt.Type);
                evt.ProcessedAt = now;
            }
            catch (Exception ex)
            {
                evt.Attempts += 1;
                _logger.LogError(ex, "Failed processing outbox event {OutboxEventId}", evt.Id);
            }
        }

        if (pending.Count > 0)
        {
            await _dbContext.SaveChangesAsync(cancellationToken);
        }
    }
}
