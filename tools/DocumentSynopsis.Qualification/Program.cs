using System.Text.Json;
using DomusMind.Application.Features.Documents;
using DomusMind.Infrastructure.Documents;
using DomusMind.Infrastructure.Integrations.Herd;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

if (args.Length != 3) throw new ArgumentException("Supply a protected qualification configuration, synthetic PDF and expected synopsis text.");
var configuration = new ConfigurationBuilder().AddJsonFile(Path.GetFullPath(args[0])).Build();
var services = new ServiceCollection();
services.AddLogging();
services.AddSingleton(TimeProvider.System);
DocumentsInfrastructureRegistration.AddDocumentsInfrastructure(services, configuration);
services.AddHerdDocumentSynopsis(configuration);
await using var provider = services.BuildServiceProvider();
using var pdf = File.OpenRead(args[1]);
using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(75));
var input = await provider.GetRequiredService<IDocumentSynopsisInput>().ReadAsync(pdf, timeout.Token);
var familyId = Guid.Parse(configuration["Qualification:FamilyId"]!);
var result = await provider.GetRequiredService<IDocumentSynopsisGenerator>()
    .GenerateAsync(familyId, Guid.NewGuid(), Guid.NewGuid(), input, timeout.Token);
if (result is not { Status: "ready", Text: { Length: > 0 and <= 240 } }
    || !result.Text.Contains(args[2], StringComparison.OrdinalIgnoreCase))
    throw new InvalidDataException("Connected synopsis qualification did not identify the expected synthetic document.");
Console.WriteLine(JsonSerializer.Serialize(new { result.Status, result.Profile, Pages = input.PngPages.Count,
    NativeText = input.Text is not null, EncodedImageBytes = input.PngPages.Sum(page => page.Length), SynopsisCharacters = result.Text.Length, SyntheticSynopsis = result.Text }));
