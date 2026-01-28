using System.Linq.Expressions;
using Keystone.Api.Features.ApiKeys.List;
using Keystone.Api.Features.ApiKeys.Create;
using Keystone.Api.Features.Attachments.ListByTask;
using Keystone.Api.Features.Attachments.Create;
using Keystone.Api.Features.Comments.ListByTask;
using Keystone.Api.Features.Comments.Create;
using Keystone.Api.Features.Invites.List;
using Keystone.Api.Features.Invites.Create;
using Keystone.Api.Features.Labels.List;
using Keystone.Api.Features.Labels.Create;
using Keystone.Api.Features.Memberships.List;
using Keystone.Api.Features.Organizations.List;
using Keystone.Api.Features.Organizations.Create;
using Keystone.Api.Features.Projects.GetById;
using Keystone.Api.Features.Projects.List;
using Keystone.Api.Features.Projects.Create;
using Keystone.Api.Features.Tasks.ListByProject;
using Keystone.Api.Features.Tasks.Create;
using Keystone.Api.Features.Tasks.Update;
using Keystone.Core.Entities;
using Keystone.Core.Enums;

namespace Keystone.Api.Features.Shared;

public static class MappingExpressions
{
    public static readonly Expression<Func<Project, ProjectListItemResponse>> ProjectListItem =
        p => new ProjectListItemResponse(p.Id, p.Name, p.Description, p.CreatedAt);

    public static readonly Expression<Func<Project, GetProjectByIdResponse>> ProjectById =
        p => new GetProjectByIdResponse(p.Id, p.OrganizationId, p.Name, p.Description, p.CreatedAt);

    public static readonly Expression<Func<TaskItem, TaskListItemResponse>> TaskListItem =
        t => new TaskListItemResponse(
            t.Id,
            t.Title,
            t.Status.ToString(),
            (int)t.Priority,
            t.DueAt,
            t.CreatedAt,
            t.UpdatedAt);

    public static readonly Expression<Func<Comment, CommentListItemResponse>> CommentListItem =
        c => new CommentListItemResponse(c.Id, c.Body, c.CreatedAt, c.AuthorUserId);

    public static readonly Expression<Func<AttachmentMeta, AttachmentMetaListItemResponse>> AttachmentListItem =
        a => new AttachmentMetaListItemResponse(a.Id, a.FileName, a.ContentType, a.SizeBytes, a.CreatedAt);

    public static readonly Expression<Func<Label, LabelListItemResponse>> LabelListItem =
        l => new LabelListItemResponse(l.Id, l.Name, l.Color, l.CreatedAt);

    public static readonly Expression<Func<ApiKey, ApiKeyListItemResponse>> ApiKeyListItem =
        k => new ApiKeyListItemResponse(k.Id, k.Name, k.Prefix, k.CreatedAt, k.LastUsedAt, k.ExpiresAt);

    public static readonly Expression<Func<Invite, InviteListItemResponse>> InviteListItem =
        i => new InviteListItemResponse(i.Id, i.Email, i.ExpiresAt, i.AcceptedAt);

    public static readonly Expression<Func<Membership, MemberListItemResponse>> MemberListItem =
        m => new MemberListItemResponse(m.UserId, m.User.Email, m.Role.ToString(), m.CreatedAt);

    public static readonly Expression<Func<Membership, OrganizationListItemResponse>> OrganizationListItem =
        m => new OrganizationListItemResponse(m.OrganizationId, m.Organization.Name, m.Organization.CreatedAt);

    public static OrganizationListItemResponse ToOrganizationListItem(this Organization organization)
    {
        return new OrganizationListItemResponse(organization.Id, organization.Name, organization.CreatedAt);
    }

    public static GetProjectByIdResponse ToProjectByIdResponse(this Project project)
    {
        return new GetProjectByIdResponse(project.Id, project.OrganizationId, project.Name, project.Description, project.CreatedAt);
    }

    public static CreateOrganizationResponse ToCreateOrganizationResponse(this Organization organization)
    {
        return new CreateOrganizationResponse(organization.Id, organization.Name, organization.CreatedAt);
    }

    public static CreateProjectResponse ToCreateProjectResponse(this Project project)
    {
        return new CreateProjectResponse(project.Id, project.OrganizationId, project.Name, project.Description, project.CreatedAt);
    }

    public static CreateInviteResponse ToCreateInviteResponse(this Invite invite)
    {
        return new CreateInviteResponse(invite.Id, invite.Email, invite.ExpiresAt);
    }

    public static CreateLabelResponse ToCreateLabelResponse(this Label label)
    {
        return new CreateLabelResponse(label.Id, label.OrganizationId, label.Name, label.Color, label.CreatedAt);
    }

    public static CreateCommentResponse ToCreateCommentResponse(this Comment comment)
    {
        return new CreateCommentResponse(comment.Id, comment.TaskId, comment.Body, comment.CreatedAt);
    }

    public static CreateAttachmentMetaResponse ToCreateAttachmentResponse(this AttachmentMeta attachment)
    {
        return new CreateAttachmentMetaResponse(
            attachment.Id,
            attachment.TaskId,
            attachment.FileName,
            attachment.ContentType,
            attachment.SizeBytes,
            attachment.CreatedAt);
    }

    public static CreateApiKeyResponse ToCreateApiKeyResponse(this ApiKey apiKey, string plainTextKey)
    {
        return new CreateApiKeyResponse(apiKey.Id, apiKey.Prefix, plainTextKey, apiKey.ExpiresAt);
    }

    public static CreateTaskResponse ToCreateTaskResponse(this TaskItem task)
    {
        return new CreateTaskResponse(
            task.Id,
            task.ProjectId,
            task.Title,
            task.Description,
            task.Status.ToString(),
            (int)task.Priority,
            task.DueAt,
            task.CreatedAt);
    }

    public static UpdateTaskResponse ToUpdateTaskResponse(this TaskItem task)
    {
        return new UpdateTaskResponse(
            task.Id,
            task.ProjectId,
            task.Title,
            task.Description,
            task.Status.ToString(),
            (int)task.Priority,
            task.DueAt,
            task.CreatedAt,
            task.UpdatedAt);
    }
}
