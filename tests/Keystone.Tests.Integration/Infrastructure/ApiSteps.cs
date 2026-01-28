using System.Net.Http.Json;
using Keystone.Api.Features.Invites.Create;
using Keystone.Api.Features.Labels.Create;
using Keystone.Api.Features.Projects.Create;
using Keystone.Api.Features.Tasks.Create;

namespace Keystone.Tests.Integration.Infrastructure;

public static class ApiSteps
{
    public static async Task<Guid> CreateProjectAsync(HttpClient client, Guid orgId, string name, string? idempotencyKey = null)
    {
        var request = new CreateProjectRequest(name, null);
        var httpRequest = new HttpRequestMessage(HttpMethod.Post, $"/api/orgs/{orgId}/projects")
        {
            Content = JsonContent.Create(request)
        };

        if (!string.IsNullOrWhiteSpace(idempotencyKey))
        {
            httpRequest.Headers.Add("IdempotencyKey", idempotencyKey);
        }

        var response = await client.SendAsync(httpRequest);
        response.EnsureSuccessStatusCode();
        var payload = await response.Content.ReadFromJsonAsync<CreateProjectResponse>();
        if (payload is null)
        {
            throw new InvalidOperationException("Create project response missing.");
        }

        return payload.ProjectId;
    }

    public static async Task<Guid> CreateTaskAsync(HttpClient client, Guid projectId, string title, int priority, string? idempotencyKey = null)
    {
        var request = new CreateTaskRequest(title, null, priority, null);
        var httpRequest = new HttpRequestMessage(HttpMethod.Post, $"/api/projects/{projectId}/tasks")
        {
            Content = JsonContent.Create(request)
        };

        if (!string.IsNullOrWhiteSpace(idempotencyKey))
        {
            httpRequest.Headers.Add("IdempotencyKey", idempotencyKey);
        }

        var response = await client.SendAsync(httpRequest);
        response.EnsureSuccessStatusCode();
        var payload = await response.Content.ReadFromJsonAsync<CreateTaskResponse>();
        if (payload is null)
        {
            throw new InvalidOperationException("Create task response missing.");
        }

        return payload.TaskId;
    }

    public static async Task<Guid> CreateLabelAsync(HttpClient client, Guid orgId, string name, string? idempotencyKey = null)
    {
        var request = new CreateLabelRequest(name, null);
        var httpRequest = new HttpRequestMessage(HttpMethod.Post, $"/api/orgs/{orgId}/labels")
        {
            Content = JsonContent.Create(request)
        };

        if (!string.IsNullOrWhiteSpace(idempotencyKey))
        {
            httpRequest.Headers.Add("IdempotencyKey", idempotencyKey);
        }

        var response = await client.SendAsync(httpRequest);
        response.EnsureSuccessStatusCode();
        var payload = await response.Content.ReadFromJsonAsync<CreateLabelResponse>();
        if (payload is null)
        {
            throw new InvalidOperationException("Create label response missing.");
        }

        return payload.LabelId;
    }

    public static async Task<Guid> CreateInviteAsync(HttpClient client, Guid orgId, string email, int expiresInHours, string? idempotencyKey = null)
    {
        var request = new CreateInviteRequest(email, expiresInHours);
        var httpRequest = new HttpRequestMessage(HttpMethod.Post, $"/api/orgs/{orgId}/invites")
        {
            Content = JsonContent.Create(request)
        };

        if (!string.IsNullOrWhiteSpace(idempotencyKey))
        {
            httpRequest.Headers.Add("IdempotencyKey", idempotencyKey);
        }

        var response = await client.SendAsync(httpRequest);
        response.EnsureSuccessStatusCode();
        var payload = await response.Content.ReadFromJsonAsync<CreateInviteResponse>();
        if (payload is null)
        {
            throw new InvalidOperationException("Create invite response missing.");
        }

        return payload.InviteId;
    }
}