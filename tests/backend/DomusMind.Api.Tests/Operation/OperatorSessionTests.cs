using System.Net;
using DomusMind.Api.Tests.Family.Behaviours;
using DomusMind.Api.Tests.Guardrails;
using DomusMind.Modules.Operation;
using DomusMind.Modules.Platform.Skills;
using FluentAssertions;
using Microsoft.Extensions.Options;

namespace DomusMind.Api.Tests.Operation;

/// <summary>
/// Who operates an installation in Production, where people enter through an OIDC provider and the session keeps no role of it.
/// </summary>
[Collection(ComposedAppCollection.Name)]
public sealed class OperatorSessionTests(ComposedApp app)
{
    private const string Machines = "/api/operation/nodes";
    private static readonly string[] Installation = ["/api/operation/homes", "/api/platform/triggers/", "/api/platform/operator-notices"];
    private static readonly ProviderAccount Luis = new("luis", "luis@example.test");

    [Fact]
    public async Task The_configured_account_operates_the_machines_and_the_installation_and_another_member_does_not()
    {
        var (installation, ana, family) = await ProviderInstallation.WithHouseholdAsync(app);
        await using var _ = installation;
        var person = await ana.AddAsync(family, "Luis", manager: true);
        var luis = await installation.SignInAsync(Luis);
        (await luis.AcceptAsync(await ana.InvitationAsync(family, person, Luis.Email))).EnsureSuccessStatusCode();

        foreach (var path in Installation.Append(Machines)) await IsAsync(ana, path, HttpStatusCode.Forbidden);

        var account = await ana.AccountAsync();
        installation.Service<IOptions<PlatformOperatorOptions>>().Value.UserIds.Add(account);
        installation.Service<IOptions<OperationHomeOperatorOptions>>().Value.UserIds.Add(account);
        foreach (var path in Installation) await IsAsync(ana, path, HttpStatusCode.OK);
        await IsAsync(ana, Machines, HttpStatusCode.Forbidden);

        installation.Service<IOptions<NodeOperatorOptions>>().Value.UserIds.Add(account);
        await IsAsync(ana, Machines, HttpStatusCode.OK);
        foreach (var path in Installation.Append(Machines)) await IsAsync(luis, path, HttpStatusCode.Forbidden);
    }

    private static async Task IsAsync(ProviderInstallation.Browser browser, string path, HttpStatusCode expected)
    {
        using var response = await browser.GetAsync(path);
        response.StatusCode.Should().Be(expected, path);
    }
}
