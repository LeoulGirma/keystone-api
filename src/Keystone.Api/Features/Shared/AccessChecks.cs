using Keystone.Api.Data;
using Keystone.Api.Infrastructure.Auth;
using Keystone.Core.Enums;
using Microsoft.EntityFrameworkCore;

namespace Keystone.Api.Features.Shared;

public static class AccessChecks
{
    public static bool HasOrgScope(CurrentUserAccessor currentUser, Guid orgId)
    {
        var scopedOrgId = currentUser.OrganizationId;
        return scopedOrgId is null || scopedOrgId == orgId;
    }

    public static async Task<bool> HasOrgMembershipAsync(AppDbContext dbContext, Guid orgId, Guid userId, CancellationToken cancellationToken)
    {
        return await dbContext.Memberships
            .AnyAsync(m => m.OrganizationId == orgId && m.UserId == userId, cancellationToken);
    }

    public static async Task<bool> IsOrgAdminOrOwnerAsync(AppDbContext dbContext, Guid orgId, Guid userId, CancellationToken cancellationToken)
    {
        return await dbContext.Memberships.AnyAsync(
            m => m.OrganizationId == orgId
                 && m.UserId == userId
                 && (m.Role == OrgRole.Owner || m.Role == OrgRole.Admin),
            cancellationToken);
    }
}
