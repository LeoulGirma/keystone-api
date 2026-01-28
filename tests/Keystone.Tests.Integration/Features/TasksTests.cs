using System.Net;
using System.Net.Http.Json;
using Keystone.Api.Features.Tasks.Update;
using Keystone.Api.Infrastructure.Errors;
using Keystone.Tests.Integration.Infrastructure;
using Xunit;

namespace Keystone.Tests.Integration.Features;

public sealed class TasksTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;

    public TasksTests(ApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Update_Task_To_Done_Sets_UpdatedAt_And_Enforces_Rule()
    {
        var client = _factory.CreateClient();
        var token = await TestHelpers.RegisterAndLoginAsync(client, $"task-{Guid.NewGuid():N}@example.com", "P@ssw0rd123");
        var authClient = TestHelpers.CreateAuthenticatedClient(_factory, token);
        var orgId = await TestHelpers.CreateOrganizationAsync(authClient, "Task Org");
        var projectId = await ApiSteps.CreateProjectAsync(authClient, orgId, "Task Project");

        var taskId = await ApiSteps.CreateTaskAsync(authClient, projectId, "Task One", 3);

        var badUpdate = new UpdateTaskRequest(null, null, "Done", null, DateTimeOffset.UtcNow.AddDays(1));
        var badResponse = await authClient.PatchAsJsonAsync($"/api/tasks/{taskId}", badUpdate);
        Assert.Equal(HttpStatusCode.BadRequest, badResponse.StatusCode);
        var error = await badResponse.Content.ReadFromJsonAsync<ApiErrorResponse>();
        Assert.NotNull(error);
        Assert.Equal("DueAtInFuture", error!.ErrorCode);

        var goodUpdate = new UpdateTaskRequest(null, null, "Done", null, DateTimeOffset.UtcNow.AddDays(-1));
        var goodResponse = await authClient.PatchAsJsonAsync($"/api/tasks/{taskId}", goodUpdate);
        goodResponse.EnsureSuccessStatusCode();

        var updated = await goodResponse.Content.ReadFromJsonAsync<UpdateTaskResponse>();
        Assert.NotNull(updated);
        Assert.Equal("Done", updated!.Status);
        Assert.NotNull(updated.UpdatedAt);
    }

    [Fact]
    public async Task Soft_Delete_Hides_Task_From_List()
    {
        var client = _factory.CreateClient();
        var token = await TestHelpers.RegisterAndLoginAsync(client, $"taskdel-{Guid.NewGuid():N}@example.com", "P@ssw0rd123");
        var authClient = TestHelpers.CreateAuthenticatedClient(_factory, token);
        var orgId = await TestHelpers.CreateOrganizationAsync(authClient, "Task Org 2");
        var projectId = await ApiSteps.CreateProjectAsync(authClient, orgId, "Task Project 2");

        var taskId = await ApiSteps.CreateTaskAsync(authClient, projectId, "Task Delete", 2);

        var deleteResponse = await authClient.DeleteAsync($"/api/tasks/{taskId}");
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        var listResponse = await authClient.GetAsync($"/api/projects/{projectId}/tasks");
        listResponse.EnsureSuccessStatusCode();
        var tasks = await listResponse.Content.ReadFromJsonAsync<List<Keystone.Api.Features.Tasks.ListByProject.TaskListItemResponse>>();

        Assert.NotNull(tasks);
        Assert.DoesNotContain(tasks!, t => t.TaskId == taskId);
    }
}