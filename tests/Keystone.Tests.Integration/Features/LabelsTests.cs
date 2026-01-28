using System.Net;
using System.Net.Http.Json;
using Keystone.Api.Data;
using Keystone.Api.Features.Labels.Assign;
using Keystone.Tests.Integration.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Keystone.Tests.Integration.Features;

public sealed class LabelsTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;

    public LabelsTests(ApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Create_Label_And_Assign_To_Task_Works()
    {
        var client = _factory.CreateClient();
        var token = await TestHelpers.RegisterAndLoginAsync(client, $"label-{Guid.NewGuid():N}@example.com", "P@ssw0rd123");
        var authClient = TestHelpers.CreateAuthenticatedClient(_factory, token);
        var orgId = await TestHelpers.CreateOrganizationAsync(authClient, "Label Org");
        var projectId = await ApiSteps.CreateProjectAsync(authClient, orgId, "Label Project");
        var taskId = await ApiSteps.CreateTaskAsync(authClient, projectId, "Label Task", 2);
        var labelId = await ApiSteps.CreateLabelAsync(authClient, orgId, "Urgent");

        var assignResponse = await authClient.PostAsJsonAsync($"/api/tasks/{taskId}/labels", new AssignLabelRequest(labelId));
        Assert.Equal(HttpStatusCode.NoContent, assignResponse.StatusCode);

        using var scope = _factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.True(db.TaskLabels.Any(tl => tl.TaskId == taskId && tl.LabelId == labelId));
    }

    [Fact]
    public async Task Unassign_Label_Removes_Link_And_Audit_Exists()
    {
        var client = _factory.CreateClient();
        var token = await TestHelpers.RegisterAndLoginAsync(client, $"label2-{Guid.NewGuid():N}@example.com", "P@ssw0rd123");
        var authClient = TestHelpers.CreateAuthenticatedClient(_factory, token);
        var orgId = await TestHelpers.CreateOrganizationAsync(authClient, "Label Org 2");
        var projectId = await ApiSteps.CreateProjectAsync(authClient, orgId, "Label Project 2");
        var taskId = await ApiSteps.CreateTaskAsync(authClient, projectId, "Label Task 2", 2);
        var labelId = await ApiSteps.CreateLabelAsync(authClient, orgId, "Low");

        await authClient.PostAsJsonAsync($"/api/tasks/{taskId}/labels", new AssignLabelRequest(labelId));
        var unassignResponse = await authClient.DeleteAsync($"/api/tasks/{taskId}/labels/{labelId}");
        Assert.Equal(HttpStatusCode.NoContent, unassignResponse.StatusCode);

        using var scope = _factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.False(db.TaskLabels.Any(tl => tl.TaskId == taskId && tl.LabelId == labelId));
        Assert.True(db.AuditEvents.Any(a => a.EntityType == "Label"));
    }
}