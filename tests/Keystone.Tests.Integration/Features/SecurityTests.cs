using System.Net;
using Keystone.Tests.Integration.Infrastructure;
using Xunit;

namespace Keystone.Tests.Integration.Features;

public sealed class SecurityTests : IClassFixture<ApiFactory>
{
    private readonly ApiFactory _factory;

    public SecurityTests(ApiFactory factory)
    {
        _factory = factory;
    }

    [Fact]
    public async Task Secured_Endpoint_Without_Auth_Returns_401()
    {
        var client = _factory.CreateClient();
        var response = await client.GetAsync("/api/orgs");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}