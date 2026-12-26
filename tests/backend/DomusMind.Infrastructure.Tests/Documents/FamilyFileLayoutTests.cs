using DomusMind.Modules.Documents;
using DomusMind.Modules.Family.Contracts;
using Microsoft.Extensions.Options;
using UglyToad.PdfPig.Writer;

namespace DomusMind.Infrastructure.Tests.Documents;

public sealed class FamilyFileLayoutTests : IDisposable
{
    private readonly string _root = Path.Combine(Path.GetTempPath(), $"family-files-{Guid.NewGuid():N}");

    [Fact]
    public void Missing_mount_marker_does_not_create_directories_or_enable_storage()
    {
        if (!OperatingSystem.IsLinux()) return;
        Directory.CreateDirectory(_root, (UnixFileMode)448);

        Assert.Null(FamilyFileLayout.Prepare(_root));
        Assert.False(new PrivateDocumentVolume(Options.Create(new DocumentPilotOptions
            { Enabled = true, FamilyFilesRoot = _root })).IsAvailable);
        Assert.Empty(Directory.GetFileSystemEntries(_root));
    }

    [Fact]
    public void Reconciles_existing_members_and_preserves_files_through_retry_and_rename()
    {
        if (!OperatingSystem.IsLinux()) return;
        var users = Prepare();
        var member = new HouseholdFileMember(Guid.NewGuid(), "First Name");
        FamilyFileLayout.ReconcileMember(users, member);
        var original = Assert.Single(Directory.GetDirectories(users));
        Assert.Equal($"first-name--{member.Id:N}", Path.GetFileName(original));
        File.WriteAllText(Path.Combine(original, "note.txt"), "synthetic");
        var intermediate = Path.Combine(users, $".rename-test--{member.Id:N}");
        Directory.Move(original, intermediate);

        var renamed = member with { DisplayName = "Second Name" };
        FamilyFileLayout.ReconcileMember(users, renamed);
        FamilyFileLayout.ReconcileMember(users, renamed);

        var actual = Assert.Single(Directory.GetDirectories(users));
        Assert.Equal($"second-name--{member.Id:N}", Path.GetFileName(actual));
        Assert.Equal("synthetic", File.ReadAllText(Path.Combine(actual, "note.txt")));
        Assert.Equal(new[] { "common", "input", "output", "users" },
            Directory.GetDirectories(_root).Select(Path.GetFileName).Order());
    }

    [Fact]
    public void Two_members_with_the_same_name_get_distinct_directories_and_duplicates_fail_closed()
    {
        if (!OperatingSystem.IsLinux()) return;
        var users = Prepare();
        var first = new HouseholdFileMember(Guid.NewGuid(), "Same Name");
        var second = first with { Id = Guid.NewGuid() };
        FamilyFileLayout.ReconcileMember(users, first);
        FamilyFileLayout.ReconcileMember(users, second);
        Assert.Equal(2, Directory.GetDirectories(users).Length);

        var conflict = Directory.CreateDirectory(Path.Combine(users, $"alternate--{first.Id:N}"));
        File.WriteAllText(Path.Combine(conflict.FullName, "note.txt"), "keep");
        Assert.Throws<IOException>(() => FamilyFileLayout.ReconcileMember(users, first with { DisplayName = "Different" }));
        Assert.Equal("keep", File.ReadAllText(Path.Combine(conflict.FullName, "note.txt")));
        Assert.Equal(3, Directory.GetDirectories(users).Length);
    }

    [Fact]
    public async Task Relocation_preserves_files_and_promotes_in_flight_uploads_to_the_new_location()
    {
        if (!OperatingSystem.IsLinux()) return;
        Prepare();
        var options = Options.Create(new DocumentPilotOptions { Enabled = true, FamilyFilesRoot = _root });
        var location = new FamilyFilesLocation(options);
        var storage = new PrivateDocumentVolume(options, location);
        var family = Guid.NewGuid();
        var original = Guid.NewGuid();
        var next = Guid.NewGuid();
        var pdf = new PdfDocumentBuilder();
        pdf.AddPage(595, 842);
        var bytes = pdf.Build();
        await using (var first = await storage.StagePdfAsync(family, new MemoryStream(bytes), bytes.Length, default))
            first.Promote(original);
        File.WriteAllText(Path.Combine(_root, "input", "sample.txt"), "keep");
        await using var staged = await storage.StagePdfAsync(family, new MemoryStream(bytes), bytes.Length, default);

        location.Relocate("", "archive");
        staged.Promote(next);

        var restarted = new FamilyFilesLocation(options);
        Assert.Equal("archive", restarted.Describe()?.Folder);
        Assert.Equal("keep", File.ReadAllText(Path.Combine(_root, "archive", "input", "sample.txt")));
        Assert.False(Directory.Exists(Path.Combine(_root, "common")));
        Assert.Equal(bytes, File.ReadAllBytes(Path.Combine(_root, "archive", "common", $"{family:N}", $"{original:N}.pdf")));
        Assert.Equal(bytes, File.ReadAllBytes(Path.Combine(_root, "archive", "common", $"{family:N}", $"{next:N}.pdf")));
        restarted.Relocate("archive", "");
        Assert.True(File.Exists(Path.Combine(_root, "input", "sample.txt")));
    }

    [Fact]
    public void Relocation_repairs_a_partially_moved_layout_and_rejects_stale_requests()
    {
        if (!OperatingSystem.IsLinux()) return;
        Prepare();
        var location = new FamilyFilesLocation(Options.Create(new DocumentPilotOptions { FamilyFilesRoot = _root }));
        File.WriteAllText(Path.Combine(_root, "output", "sample.txt"), "keep");
        Directory.CreateDirectory(Path.Combine(_root, "archive"), (UnixFileMode)448);
        Directory.Move(Path.Combine(_root, "output"), Path.Combine(_root, "archive", "output"));
        File.WriteAllText(Path.Combine(_root, ".domusmind-family-files-path.json"),
            """{"Folder":"","Pending":"archive"}""");

        Assert.Null(location.ActiveRoot());
        Assert.Equal(Path.Combine(_root, "archive", "users"), location.Prepare());
        Assert.Equal("keep", File.ReadAllText(Path.Combine(_root, "archive", "output", "sample.txt")));
        Assert.Equal("family_storage_changed",
            Assert.Throws<DomusMind.Modules.Documents.Contracts.DocumentException>(() => location.Relocate("", "elsewhere")).Code);
        Assert.Equal("family_storage_invalid_folder",
            Assert.Throws<DomusMind.Modules.Documents.Contracts.DocumentException>(() => location.Relocate("archive", "../outside")).Code);
        Directory.CreateDirectory(Path.Combine(_root, "occupied"), (UnixFileMode)448);
        File.WriteAllText(Path.Combine(_root, "occupied", "other.txt"), "keep");
        Assert.Equal("family_storage_destination_occupied",
            Assert.Throws<DomusMind.Modules.Documents.Contracts.DocumentException>(() => location.Relocate("archive", "occupied")).Code);
    }

    [Fact]
    public async Task Managed_pdf_uses_common_and_becomes_unavailable_if_the_marker_is_removed()
    {
        if (!OperatingSystem.IsLinux()) return;
        Prepare();
        var storage = new PrivateDocumentVolume(Options.Create(new DocumentPilotOptions
            { Enabled = true, FamilyFilesRoot = _root }));
        var pdf = new PdfDocumentBuilder();
        pdf.AddPage(595, 842);
        var bytes = pdf.Build();
        var family = Guid.NewGuid();
        var revision = Guid.NewGuid();

        await using var staged = await storage.StagePdfAsync(family, new MemoryStream(bytes), bytes.Length, default);
        staged.Promote(revision);
        Assert.Equal(bytes, File.ReadAllBytes(Path.Combine(_root, "common", $"{family:N}", $"{revision:N}.pdf")));
        File.Delete(Path.Combine(_root, FamilyFileLayout.MountMarker));
        Assert.False(storage.IsAvailable);
        Assert.Throws<DomusMind.Modules.Documents.Contracts.DocumentException>(() => storage.OpenPdf(family, revision));
    }

    private string Prepare()
    {
        if (!OperatingSystem.IsLinux())
            throw new PlatformNotSupportedException();
        Directory.CreateDirectory(_root, (UnixFileMode)448);
        File.WriteAllText(Path.Combine(_root, FamilyFileLayout.MountMarker), "");
        return Assert.IsType<string>(FamilyFileLayout.Prepare(_root));
    }

    public void Dispose()
    {
        if (Directory.Exists(_root))
            Directory.Delete(_root, recursive: true);
    }
}
