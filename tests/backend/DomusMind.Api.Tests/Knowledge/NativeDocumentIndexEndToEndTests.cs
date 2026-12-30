using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using DomusMind.Modules.Documents.Contracts;
using DomusMind.Modules.ModelGateway.Contracts;
using FluentAssertions;

namespace DomusMind.Api.Tests.Knowledge;

public sealed partial class KnowledgeRemovalEndToEndTests
{
    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task An_uploaded_household_pdf_reports_whether_it_has_searchable_text(bool hasText)
    {
        if (!OperatingSystem.IsLinux()) return;
        var admin = await Languages.PostgreSqlServer.AdminConnectionStringAsync();
        var core = await CreateDatabaseAsync(admin, "document_core");
        var ledger = await CreateDatabaseAsync(admin, "document_ledger");
        var directory = Directory.CreateTempSubdirectory("domusmind-native-index-");
        try
        {
            var model = new FixedDocumentModel();
            await using var host = StartHost(core, ledger, directory.FullName, model);
            using var client = await SignedInAsync(host);
            using var create = await client.PostAsJsonAsync("/api/families", new
            {
                name = "Synthetic household",
                primaryLanguageCode = "en",
            });
            create.StatusCode.Should().Be(HttpStatusCode.Created, await create.Content.ReadAsStringAsync());
            var family = (await create.Content.ReadFromJsonAsync<JsonElement>()).GetProperty("familyId").GetGuid();
            using var onboarding = await client.PostAsJsonAsync($"/api/families/{family}/onboarding", new
            {
                selfName = "Synthetic owner",
                additionalMembers = Array.Empty<object>(),
            });
            onboarding.StatusCode.Should().Be(HttpStatusCode.OK, await onboarding.Content.ReadAsStringAsync());
            var documents = $"/api/families/{family}/documents";

            using var upload = new MultipartFormDataContent();
            upload.Add(new StringContent(Guid.NewGuid().ToString("D")), "RequestId");
            upload.Add(new StringContent("Synthetic boiler contract"), "Title");
            upload.Add(new StringContent("Synthetic test fixture"), "Provenance");
            upload.Add(new ByteArrayContent(FixturePdf(hasText)), "Pdf", "fixture.pdf");
            using var register = await client.PostAsync(documents + "/pdf", upload);
            register.StatusCode.Should().Be(HttpStatusCode.Created, await register.Content.ReadAsStringAsync());
            var document = (await register.Content.ReadFromJsonAsync<DocumentModel>())!;

            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(55));
            DocumentContentIndexModel? index;
            do
            {
                index = await client.GetFromJsonAsync<DocumentContentIndexModel>($"{documents}/{document.Id}/index", timeout.Token);
                if (index?.State is "pending" or "reading") await Task.Delay(TimeSpan.FromMilliseconds(500), timeout.Token);
            }
            while (index?.State is "pending" or "reading");

            index.Should().BeEquivalentTo(new { State = hasText ? "ready" : "no_text", FileRevision = 1 });
            if (!hasText)
            {
                (await SearchAsync(client)).Passages.Should().BeEmpty();
                model.Calls.Should().Be(0);
                return;
            }

            (await SearchAsync(client)).Passages.Should().ContainSingle()
                .Which.Place.Should().Be("page 1");

            using var question = await client.PostAsJsonAsync($"/api/families/{family}/documents/questions", new
            {
                question = "When does the boiler service contract renew?",
                locale = "en",
                documentId = document.Id,
                fileRevision = 1,
            });
            question.StatusCode.Should().Be(HttpStatusCode.OK, await question.Content.ReadAsStringAsync());
            var answer = (await question.Content.ReadFromJsonAsync<DocumentQuestionModel>())!;
            answer.Status.Should().Be("answered");
            answer.Quotes.Should().ContainSingle().Which.StartPage.Should().Be(1);
            model.Calls.Should().BeGreaterThanOrEqualTo(1);

            using var delete = await client.DeleteAsync($"{documents}/{document.Id}?expectedVersion={document.Version}");
            delete.StatusCode.Should().Be(HttpStatusCode.OK, await delete.Content.ReadAsStringAsync());
            (await SearchAsync(client)).Passages.Should().BeEmpty();
            (await CountAsync(core, "SELECT count(*) FROM knowledge.passages")).Should().Be(0);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    private sealed class FixedDocumentModel : ILocalDocumentModel
    {
        public bool IsConfigured => true;
        public int Calls { get; private set; }
        public Task<LocalDocumentCompletion?> CompleteAsync(string instruction, string data, IReadOnlyList<string> pngPages,
            CancellationToken cancellationToken)
        {
            Calls++;
            using var payload = JsonDocument.Parse(data);
            var evidence = payload.RootElement.GetProperty("excerpts").EnumerateArray().Single();
            var id = evidence.GetProperty("id").GetString();
            var text = evidence.GetProperty("text").GetString();
            return Task.FromResult<LocalDocumentCompletion?>(new LocalDocumentCompletion(
                JsonSerializer.Serialize(new { status = "answered", quotes = new[] { new { evidenceId = id, text } } }),
                "synthetic-test-model"));
        }
    }

    private static byte[] FixturePdf(bool hasText)
    {
        var pageText = hasText ? "BT /F1 14 Tf 40 740 Td (The boiler service contract renews in March.) Tj ET\n" : string.Empty;
        string[] objects =
        [
            "<< /Type /Catalog /Pages 2 0 R >>",
            "<< /Type /Pages /Kids [3 0 R] /Count 1 >>",
            "<< /Type /Page /Parent 2 0 R /MediaBox [0 0 595 842] /Resources << /Font << /F1 5 0 R >> >> /Contents 4 0 R >>",
            $"<< /Length {pageText.Length} >>\nstream\n{pageText}endstream",
            "<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>",
        ];
        using var buffer = new MemoryStream();
        void Append(string text) => buffer.Write(Encoding.ASCII.GetBytes(text));

        Append("%PDF-1.4\n");
        var offsets = new List<long>();
        for (var index = 0; index < objects.Length; index++)
        {
            offsets.Add(buffer.Position);
            Append($"{index + 1} 0 obj\n{objects[index]}\nendobj\n");
        }

        var xref = buffer.Position;
        Append($"xref\n0 {objects.Length + 1}\n0000000000 65535 f \n");
        foreach (var offset in offsets) Append($"{offset:D10} 00000 n \n");
        Append($"trailer\n<< /Size {objects.Length + 1} /Root 1 0 R >>\nstartxref\n{xref}\n%%EOF\n");
        return buffer.ToArray();
    }
}
