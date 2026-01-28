using System.Text.Json;
using Keystone.Api.Infrastructure.Auth;
using Keystone.Core.Abstractions;
using Keystone.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
using Microsoft.EntityFrameworkCore.Diagnostics;

namespace Keystone.Api.Data.Interceptors;

public sealed class AuditSaveChangesInterceptor : SaveChangesInterceptor
{
    private readonly CurrentUserAccessor _currentUser;

    public AuditSaveChangesInterceptor(CurrentUserAccessor currentUser)
    {
        _currentUser = currentUser;
    }

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        AddAuditEvents(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        AddAuditEvents(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private void AddAuditEvents(DbContext? context)
    {
        if (context is null)
        {
            return;
        }

        var now = DateTimeOffset.UtcNow;
        var actorUserId = _currentUser.UserId;
        var entries = context.ChangeTracker.Entries().ToList();

        foreach (var entry in entries)
        {
            if (entry.Entity is AuditEvent or OutboxEvent or IdempotencyRecord)
            {
                continue;
            }

            if (entry.Entity is Invite invite)
            {
                if (entry.State == EntityState.Added)
                {
                    var metadata = new Dictionary<string, object?>
                    {
                        ["inviteId"] = invite.Id,
                        ["orgId"] = invite.OrganizationId,
                        ["invitedEmail"] = invite.Email
                    };

                    context.Add(BuildAuditEventWithMetadata(
                        now,
                        actorUserId,
                        "InviteCreated",
                        nameof(Invite),
                        invite.Id.ToString(),
                        metadata));
                }
                else if (entry.State == EntityState.Modified
                         && entry.Property(nameof(Invite.AcceptedAt)).IsModified
                         && invite.AcceptedAt is not null)
                {
                    var createdUserId = ResolveCreatedUserId(entries, invite.Email);
                    var metadata = new Dictionary<string, object?>
                    {
                        ["acceptedVia"] = "InviteToken",
                        ["inviteId"] = invite.Id,
                        ["orgId"] = invite.OrganizationId,
                        ["invitedEmail"] = invite.Email,
                        ["createdUserId"] = createdUserId
                    };

                    context.Add(BuildAuditEventWithMetadata(
                        now,
                        actorUserId,
                        "InviteAccepted",
                        nameof(Invite),
                        invite.Id.ToString(),
                        metadata));
                }

                continue;
            }

            if (entry.Entity is Membership membership)
            {
                if (entry.State == EntityState.Modified && entry.Property(nameof(Membership.Role)).IsModified)
                {
                    context.Add(BuildAuditEvent(now, actorUserId, "Update", "Membership", membership.Id.ToString(), entry));
                }

                continue;
            }

            if (entry.Entity is Organization or Invite or Project or TaskItem or Comment or Label or ApiKey)
            {
                var action = ResolveAction(entry);
                if (action is null)
                {
                    continue;
                }

                var entityId = GetEntityId(entry);
                context.Add(BuildAuditEvent(now, actorUserId, action, entry.Entity.GetType().Name, entityId, entry));
            }
        }
    }

    private static string? ResolveAction(EntityEntry entry)
    {
        if (entry.State == EntityState.Added)
        {
            return "Create";
        }

        if (entry.State == EntityState.Deleted)
        {
            return "Delete";
        }

        if (entry.State == EntityState.Modified)
        {
            if (entry.Entity is ISoftDeletable && entry.Property(nameof(ISoftDeletable.IsDeleted)).IsModified)
            {
                var deletedValue = entry.Property(nameof(ISoftDeletable.IsDeleted)).CurrentValue;
                if (deletedValue is bool deleted && deleted)
                {
                    return "Delete";
                }
            }

            return "Update";
        }

        return null;
    }

    private static string GetEntityId(EntityEntry entry)
    {
        var property = entry.Properties.FirstOrDefault(p => p.Metadata.Name == "Id");
        return property?.CurrentValue?.ToString() ?? string.Empty;
    }

    private static Guid? ResolveCreatedUserId(IEnumerable<EntityEntry> entries, string email)
    {
        foreach (var entry in entries)
        {
            if (entry.Entity is User user && entry.State == EntityState.Added)
            {
                if (string.Equals(user.Email, email, StringComparison.OrdinalIgnoreCase))
                {
                    return user.Id;
                }
            }
        }

        return null;
    }

    private static AuditEvent BuildAuditEvent(
        DateTimeOffset timestamp,
        Guid? actorUserId,
        string action,
        string entityType,
        string entityId,
        EntityEntry entry)
    {
        var metadata = new Dictionary<string, object?>
        {
            ["entityId"] = entityId,
            ["changes"] = entry.Properties
                .Where(p => p.IsModified)
                .ToDictionary(p => p.Metadata.Name, p => p.CurrentValue)
        };

        return new AuditEvent
        {
            Id = Guid.NewGuid(),
            ActorUserId = actorUserId,
            Action = action,
            EntityType = entityType,
            EntityId = entityId,
            Timestamp = timestamp,
            MetadataJson = JsonSerializer.Serialize(metadata)
        };
    }

    private static AuditEvent BuildAuditEventWithMetadata(
        DateTimeOffset timestamp,
        Guid? actorUserId,
        string action,
        string entityType,
        string entityId,
        IDictionary<string, object?> metadata)
    {
        return new AuditEvent
        {
            Id = Guid.NewGuid(),
            ActorUserId = actorUserId,
            Action = action,
            EntityType = entityType,
            EntityId = entityId,
            Timestamp = timestamp,
            MetadataJson = JsonSerializer.Serialize(metadata)
        };
    }
}
