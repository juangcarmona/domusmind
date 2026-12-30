using System.Security.Claims;
using DomusMind.Modules.Operation;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Api.Tests.Operation;

public sealed class NodeOperatorPolicyTests
{
    [Theory]
    [InlineData(true, true, "", true)]
    [InlineData(true, false, "", false)]
    [InlineData(false, true, "", false)]
    [InlineData(true, false, "manager", false)]
    [InlineData(true, false, "operator", true)]
    public async Task Node_administration_recognizes_only_explicit_operators_and_requires_authentication(
        bool authenticated, bool configured, string role, bool allowed)
    {
        var owner = Guid.NewGuid();
        var user = configured ? owner : Guid.NewGuid();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["Operation:Operators:UserIds:0"] = owner.ToString(),
            ["Platform:Operators:UserIds:0"] = user.ToString()
        }).Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddOperationModule(configuration);
        using var provider = services.BuildServiceProvider();
        var identity = new ClaimsIdentity([new Claim(ClaimTypes.NameIdentifier, user.ToString()), new Claim(ClaimTypes.Role, role)],
            authenticated ? "production-bff" : null);
        var result = await provider.GetRequiredService<IAuthorizationService>()
            .AuthorizeAsync(new ClaimsPrincipal(identity), null, OperationPolicies.Operator);
        Assert.Equal(allowed, result.Succeeded);
    }
}
