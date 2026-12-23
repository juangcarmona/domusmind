#:property PublishAot=false
#:property PublishTrimmed=false
#:project ../src/backend/DomusMind.Infrastructure/DomusMind.Infrastructure.csproj

// Used by Herd's process fixture. The real DomusMind registration supplies the client.
using System.Globalization;
using System.Text.Json;
using DomusMind.Application.Abstractions.Integrations.Herd;
using DomusMind.Infrastructure.Integrations.Herd;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

string Fixture(string name) => Environment.GetEnvironmentVariable(name)
    ?? throw new InvalidOperationException("Missing Herd fixture settings.");

var endpoint = new Uri(Fixture("HERD_FAMILY_URL"));
if (endpoint.Scheme != "https" || !endpoint.IsLoopback || endpoint.AbsolutePath != "/family/v1/synthesize")
    throw new InvalidOperationException("Use only the synthetic Herd loopback fixture.");

var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
{
    ["HerdFamily:Enabled"] = "true",
    ["HerdFamily:Endpoint"] = endpoint.AbsoluteUri,
    ["HerdFamily:TrustCertificateFile"] = Fixture("HERD_FAMILY_CA"),
    ["HerdFamily:ClientCertificateFile"] = Fixture("HERD_FAMILY_CERT"),
    ["HerdFamily:ClientPrivateKeyFile"] = Fixture("HERD_FAMILY_KEY"),
}).Build();

var options = JsonSerializerOptions.Web;
var request = JsonSerializer.Deserialize<FixtureRequest>(await Console.In.ReadToEndAsync(), options)
    ?? throw new InvalidOperationException("Missing Herd fixture request.");
if (request.Protocol != "herd-family/1" || request.Status is not ("ok" or "incomplete"))
    throw new InvalidOperationException("Unexpected Herd fixture request.");

var operation = request.Operation switch
{
    "agenda" => HerdFamilyOperation.Agenda,
    "lists" => HerdFamilyOperation.Lists,
    _ => throw new InvalidOperationException("Unexpected Herd fixture operation."),
};
var rows = request.Rows.Select(row => new HerdFamilyEvidenceRow(row.Title,
    row.Time is null ? null : TimeOnly.ParseExact(row.Time, "HH:mm", CultureInfo.InvariantCulture), row.Parent, row.Checked)).ToArray();
await using var services = new ServiceCollection().AddLogging().AddHerdFamilySynthesis(configuration).BuildServiceProvider();
var client = services.GetRequiredService<IHerdFamilySynthesisClient>();
var result = await client.SynthesizeAsync(new(request.HouseholdId, request.AudienceId, operation, request.Date,
    request.TimeZone, request.Question, rows, request.Status == "incomplete", request.RequestId));
if (result is null) throw new InvalidOperationException("The configured Herd fixture rejected the synthetic projection.");
Console.WriteLine(JsonSerializer.Serialize(result, options));

sealed record FixtureRequest(string Protocol, Guid RequestId, Guid HouseholdId, Guid AudienceId,
    string Operation, string Status, string Question, FixtureRow[] Rows, DateOnly? Date, string? TimeZone);
sealed record FixtureRow(string Title, string? Time, string? Parent, bool? Checked);
