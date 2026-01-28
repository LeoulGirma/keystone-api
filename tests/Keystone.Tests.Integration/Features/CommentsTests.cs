using System.Net;
using System.Net.Http.Json;
using Keystone.Api.Features.Comments.Create;
using Keystone.Api.Features.Comments.ListByTask;
using Keystone.Api.Infrastructure.Errors;
using Keystone.Tests.Integration.Infrastructure;
using Xunit;

namespace Keystone.Tests.Integration.Features;

public sealed class CommentsTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;

    public CommentsTests(ApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Add_Comment_Then_List_Returns_It()
    {
        var client = _factory.CreateClient();
        var token = await TestHelpers.RegisterAndLoginAsync(client, $"comment-{Guid.NewGuid():N}@example.com", "P@ssw0rd123");
        var authClient = TestHelpers.CreateAuthenticatedClient(_factory, token);
        var orgId = await TestHelpers.CreateOrganizationAsync(authClient, "Comment Org");
        var projectId = await ApiSteps.CreateProjectAsync(authClient, orgId, "Comment Project");
        var taskId = await ApiSteps.CreateTaskAsync(authClient, projectId, "Comment Task", 3);

        var createResponse = await authClient.PostAsJsonAsync($"/api/tasks/{taskId}/comments", new CreateCommentRequest("Hello"));
        createResponse.EnsureSuccessStatusCode();

        var listResponse = await authClient.GetAsync($"/api/tasks/{taskId}/comments");
        listResponse.EnsureSuccessStatusCode();
        var comments = await listResponse.Content.ReadFromJsonAsync<List<CommentListItemResponse>>();

        Assert.NotNull(comments);
        Assert.Contains(comments!, c => c.Body == "Hello");
    }

    [Fact]
    public async Task Empty_Comment_Returns_Validation_Error()
    {
        var client = _factory.CreateClient();
        var token = await TestHelpers.RegisterAndLoginAsync(client, $"comment2-{Guid.NewGuid():N}@example.com", "P@ssw0rd123");
        var authClient = TestHelpers.CreateAuthenticatedClient(_factory, token);
        var orgId = await TestHelpers.CreateOrganizationAsync(authClient, "Comment Org 2");
        var projectId = await ApiSteps.CreateProjectAsync(authClient, orgId, "Comment Project 2");
        var taskId = await ApiSteps.CreateTaskAsync(authClient, projectId, "Comment Task 2", 3);

        var response = await authClient.PostAsJsonAsync($"/api/tasks/{taskId}/comments", new CreateCommentRequest(""));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<ApiErrorResponse>();
        Assert.NotNull(error);
        Assert.Equal("ValidationError", error!.ErrorCode);
    }
}