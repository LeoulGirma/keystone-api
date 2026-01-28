using System.Text.Json;
using Keystone.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Keystone.Api.Data.Interceptors;

public sealed class OutboxSaveChangesInterceptor : SaveChangesInterceptor
{
    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        AddOutboxEvents(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        AddOutboxEvents(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private static void AddOutboxEvents(DbContext? context)
    {
        if (context is null)
        {
            return;
        }

        var now = DateTimeOffset.UtcNow;
        var entries = context.ChangeTracker.Entries().ToList();
        foreach (var entry in entries)
        {
            if (entry.Entity is OutboxEvent or AuditEvent or IdempotencyRecord)
            {
                continue;
            }

            switch (entry.Entity)
            {
                case Invite invite:
                    if (entry.State == EntityState.Modified && entry.Property(nameof(Invite.AcceptedAt)).IsModified && invite.AcceptedAt is not null)
                    {
                        var payload = JsonSerializer.Serialize(new
                        {
                            invite.Id,
                            invite.OrganizationId,
                            invite.Email
                        });

                        context.Add(new OutboxEvent
                        {
                            Id = Guid.NewGuid(),
                            Type = "InviteAccepted",
                            PayloadJson = payload,
                            OccurredAt = now,
                            Attempts = 0
                        });
                    }
                    break;
                case Project project:
                    if (entry.State == EntityState.Added)
                    {
                        var payload = JsonSerializer.Serialize(new
                        {
                            project.Id,
                            project.OrganizationId
                        });

                        context.Add(new OutboxEvent
                        {
                            Id = Guid.NewGuid(),
                            Type = "ProjectCreated",
                            PayloadJson = payload,
                            OccurredAt = now,
                            Attempts = 0
                        });
                    }
                    break;
                case ApiKey apiKey:
                    if (entry.State == EntityState.Added)
                    {
                        var payload = JsonSerializer.Serialize(new
                        {
                            apiKey.Id,
                            apiKey.OrganizationId,
                            apiKey.Prefix
                        });

                        context.Add(new OutboxEvent
                        {
                            Id = Guid.NewGuid(),
                            Type = "ApiKeyCreated",
                            PayloadJson = payload,
                            OccurredAt = now,
                            Attempts = 0
                        });
                    }
                    break;
            }
        }
    }
}
