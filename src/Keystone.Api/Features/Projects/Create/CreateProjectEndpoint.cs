using FluentValidation;
using Keystone.Api.Data;
using Keystone.Api.Features.Shared;
using Keystone.Api.Infrastructure.Auth;
using Keystone.Api.Infrastructure.Errors;
using Keystone.Api.Infrastructure.Idempotency;
using Keystone.Api.Infrastructure.Results;
using Keystone.Api.Infrastructure.Telemetry;
using Keystone.Core.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Http.HttpResults;

namespace Keystone.Api.Features.Projects.Create;

public static class CreateProjectEndpoint
{
    public static void Map(IEndpointRouteBuilder app)
    {
        app.MapPost("/api/orgs/{orgId:guid}/projects", Handle)
            .WithMetadata(new IdempotencyMetadata());
    }

    private static async Task<Results<Created<CreateProjectResponse>, BadRequest<ApiErrorResponse>, NotFound<ApiErrorResponse>, Conflict<ApiErrorResponse>, JsonHttpResult<ApiErrorResponse>>> Handle(
        Guid orgId,
        CreateProjectRequest request,
        IValidator<CreateProjectRequest> validator,
        AppDbContext dbContext,
        CurrentUserAccessor currentUser,
        HttpContext context,
        CancellationToken cancellationToken)
    {
        if (!AccessChecks.HasOrgScope(currentUser, orgId))
        {
            return Result<CreateProjectResponse>
                .Fail(StatusCodes.Status403Forbidden, "Forbidden", "Not allowed.")
                .ToHttpCreatedWithAuth(context);
        }

        var userId = currentUser.UserId;
        if (userId is not null)
        {
            var hasMembership = await AccessChecks.HasOrgMembershipAsync(dbContext, orgId, userId.Value, cancellationToken);
            if (!hasMembership)
            {
                return Result<CreateProjectResponse>
                    .Fail(StatusCodes.Status403Forbidden, "Forbidden", "Not allowed.")
                    .ToHttpCreatedWithAuth(context);
            }
        }

        var validation = await validator.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
        {
            var error = validation.ToApiErrorResponse(context.TraceIdentifier);
            return Result<CreateProjectResponse>
                .Fail(StatusCodes.Status400BadRequest, error.ErrorCode, error.Message, error.Errors)
                .ToHttpCreatedWithAuth(context);
        }

        var orgExists = await dbContext.Organizations.AnyAsync(o => o.Id == orgId, cancellationToken);
        if (!orgExists)
        {
            return Result<CreateProjectResponse>
                .Fail(StatusCodes.Status404NotFound, "NotFound", "Organization not found.")
                .ToHttpCreatedWithAuth(context);
        }

        var now = DateTimeOffset.UtcNow;
        var project = new Project
        {
            Id = Guid.NewGuid(),
            OrganizationId = orgId,
            Name = request.Name.Trim(),
            Description = request.Description?.Trim(),
            CreatedAt = now
        };

        dbContext.Projects.Add(project);
        await dbContext.SaveChangesAsync(cancellationToken);

        KeystoneMetrics.ProjectsCreated.Add(1);

        var response = project.ToCreateProjectResponse();
        return Result<CreateProjectResponse>
            .Created($"/api/projects/{project.Id}", response)
            .ToHttpCreatedWithAuth(context);
    }
}
