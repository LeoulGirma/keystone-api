using System.Net;
using System.Net.Http.Json;
using Keystone.Api.Features.Attachments.Create;
using Keystone.Api.Features.Attachments.ListByTask;
using Keystone.Api.Infrastructure.Errors;
using Keystone.Tests.Integration.Infrastructure;
using Xunit;

namespace Keystone.Tests.Integration.Features;

public sealed class AttachmentsTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;

    public AttachmentsTests(ApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Add_Attachment_Metadata_Then_List_Returns_It()
    {
        var client = _factory.CreateClient();
        var token = await TestHelpers.RegisterAndLoginAsync(client, $"attach-{Guid.NewGuid():N}@example.com", "P@ssw0rd123");
        var authClient = TestHelpers.CreateAuthenticatedClient(_factory, token);
        var orgId = await TestHelpers.CreateOrganizationAsync(authClient, "Attach Org");
        var projectId = await ApiSteps.CreateProjectAsync(authClient, orgId, "Attach Project");
        var taskId = await ApiSteps.CreateTaskAsync(authClient, projectId, "Attach Task", 3);

        var createResponse = await authClient.PostAsJsonAsync($"/api/tasks/{taskId}/attachments", new CreateAttachmentMetaRequest("file.txt", "text/plain", 10));
        createResponse.EnsureSuccessStatusCode();

        var listResponse = await authClient.GetAsync($"/api/tasks/{taskId}/attachments");
        listResponse.EnsureSuccessStatusCode();
        var attachments = await listResponse.Content.ReadFromJsonAsync<List<AttachmentMetaListItemResponse>>();

        Assert.NotNull(attachments);
        Assert.Contains(attachments!, a => a.FileName == "file.txt");
    }

    [Fact]
    public async Task Attachment_Size_Too_Large_Returns_Validation_Error()
    {
        var client = _factory.CreateClient();
        var token = await TestHelpers.RegisterAndLoginAsync(client, $"attach2-{Guid.NewGuid():N}@example.com", "P@ssw0rd123");
        var authClient = TestHelpers.CreateAuthenticatedClient(_factory, token);
        var orgId = await TestHelpers.CreateOrganizationAsync(authClient, "Attach Org 2");
        var projectId = await ApiSteps.CreateProjectAsync(authClient, orgId, "Attach Project 2");
        var taskId = await ApiSteps.CreateTaskAsync(authClient, projectId, "Attach Task 2", 3);

        var response = await authClient.PostAsJsonAsync($"/api/tasks/{taskId}/attachments", new CreateAttachmentMetaRequest("big.bin", "application/octet-stream", 100000001));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var error = await response.Content.ReadFromJsonAsync<ApiErrorResponse>();
        Assert.NotNull(error);
        Assert.Equal("ValidationError", error!.ErrorCode);
    }
}