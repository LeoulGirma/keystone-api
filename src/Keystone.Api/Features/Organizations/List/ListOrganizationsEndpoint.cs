using Keystone.Api.Data;
using Keystone.Api.Features.Shared;
using Keystone.Api.Infrastructure.Auth;
using Keystone.Api.Infrastructure.Errors;
using Microsoft.EntityFrameworkCore;
using Keystone.Api.Infrastructure.Results;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Keystone.Api.Features.Organizations.List;

public static class ListOrganizationsEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapGet("/api/orgs", Handle);
    }

    private static async Task<Results<Ok<List<OrganizationListItemResponse>>, BadRequest<ApiErrorResponse>, NotFound<ApiErrorResponse>, Conflict<ApiErrorResponse>, JsonHttpResult<ApiErrorResponse>>> Handle(
        AppDbContext dbContext,
        CurrentUserAccessor currentUser,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        var scopedOrgId = currentUser.OrganizationId;
        if (scopedOrgId is not null)
        {
            var org = await dbContext.Organizations
                .FirstOrDefaultAsync(o => o.Id == scopedOrgId, cancellationToken);

            if (org is null)
            {
                return Result<List<OrganizationListItemResponse>>
                    .Ok(new List<OrganizationListItemResponse>())
                    .ToHttpOkWithAuth(context);
            }

            var apiKeyResponse = new List<OrganizationListItemResponse>
            {
                org.ToOrganizationListItem()
            };

            return Result<List<OrganizationListItemResponse>>
                .Ok(apiKeyResponse)
                .ToHttpOkWithAuth(context);
        }

        var userId = currentUser.UserId;
        if (userId is null)
        {
            return Result<List<OrganizationListItemResponse>>
                .Fail(StatusCodes.Status401Unauthorized, "Unauthorized", "Authentication required.")
                .ToHttpOkWithAuth(context);
        }

        var orgs = await dbContext.Memberships
            .Where(m => m.UserId == userId)
            .Select(MappingExpressions.OrganizationListItem)
            .ToListAsync(cancellationToken);

        return Result<List<OrganizationListItemResponse>>
            .Ok(orgs)
            .ToHttpOkWithAuth(context);
    }
}
