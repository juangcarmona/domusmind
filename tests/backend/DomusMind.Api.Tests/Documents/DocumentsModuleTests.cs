using DomusMind.Application.Features.Documents;
using DomusMind.Modules.Documents;
using DomusMind.Modules.Documents.Contracts;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Configuration;

namespace DomusMind.Api.Tests.Documents;

public sealed class DocumentsModuleTests
{
    [Fact]
    public void The_module_registers_its_pdf_text_extractor()
    {
        using var services = new ServiceCollection().AddDocumentsModule(new ConfigurationBuilder().Build())
            .BuildServiceProvider();
        services.GetRequiredService<IDocumentStorage>().Should().BeOfType<PrivateDocumentVolume>();
        services.GetRequiredService<IDocumentTextExtractor>()
            .Should().BeOfType<PdfDocumentTextExtractor>();
        services.GetRequiredService<IDocumentSynopsisInput>()
            .Should().BeOfType<PdfSynopsisInput>();
    }
}
