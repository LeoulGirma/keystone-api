using System.Net;
using System.Net.Http.Json;
using Keystone.Api.Data;
using Keystone.Api.Features.Projects.Create;
using Keystone.Api.Features.Projects.List;
using Keystone.Tests.Integration.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Keystone.Tests.Integration.Features;

public sealed class ProjectsTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;

    public ProjectsTests(ApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Create_Project_Is_Idempotent()
    {
        var client = _factory.CreateClient();
        var token = await TestHelpers.RegisterAndLoginAsync(client, $"proj-{Guid.NewGuid():N}@example.com", "P@ssw0rd123");
        var authClient = TestHelpers.CreateAuthenticatedClient(_factory, token);
        var orgId = await TestHelpers.CreateOrganizationAsync(authClient, "Project Org");

        var idempotencyKey = Guid.NewGuid().ToString("N");
        var request = new CreateProjectRequest("Project One", null);

        var first = new HttpRequestMessage(HttpMethod.Post, $"/api/orgs/{orgId}/projects")
        {
            Content = JsonContent.Create(request)
        };
        first.Headers.Add("IdempotencyKey", idempotencyKey);

        var firstResponse = await authClient.SendAsync(first);
        firstResponse.EnsureSuccessStatusCode();
        var firstPayload = await firstResponse.Content.ReadFromJsonAsync<CreateProjectResponse>();

        var second = new HttpRequestMessage(HttpMethod.Post, $"/api/orgs/{orgId}/projects")
        {
            Content = JsonContent.Create(request)
        };
        second.Headers.Add("IdempotencyKey", idempotencyKey);

        var secondResponse = await authClient.SendAsync(second);
        secondResponse.EnsureSuccessStatusCode();
        var secondPayload = await secondResponse.Content.ReadFromJsonAsync<CreateProjectResponse>();

        Assert.NotNull(firstPayload);
        Assert.NotNull(secondPayload);
        Assert.Equal(firstPayload!.ProjectId, secondPayload!.ProjectId);
    }

    [Fact]
    public async Task Delete_Project_Soft_Deletes_And_Audits()
    {
        var client = _factory.CreateClient();
        var email = $"projdel-{Guid.NewGuid():N}@example.com";
        var password = "P@ssw0rd123";
        var token = await TestHelpers.RegisterAndLoginAsync(client, email, password);
        var authClient = TestHelpers.CreateAuthenticatedClient(_factory, token);
        var orgId = await TestHelpers.CreateOrganizationAsync(authClient, "Project Delete Org");
        var projectId = await ApiSteps.CreateProjectAsync(authClient, orgId, "Delete Me");

        var ownerToken = await TestHelpers.LoginAsync(client, email, password);
        authClient = TestHelpers.CreateAuthenticatedClient(_factory, ownerToken);

        var deleteResponse = await authClient.DeleteAsync($"/api/projects/{projectId}");
        Assert.Equal(HttpStatusCode.NoContent, deleteResponse.StatusCode);

        var listResponse = await authClient.GetAsync($"/api/orgs/{orgId}/projects");
        listResponse.EnsureSuccessStatusCode();
        var list = await listResponse.Content.ReadFromJsonAsync<List<ProjectListItemResponse>>();

        Assert.NotNull(list);
        Assert.DoesNotContain(list!, item => item.ProjectId == projectId);

        using var scope = _factory.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();
        Assert.True(db.AuditEvents.Any(a => a.EntityType == "Project"));
    }
}
