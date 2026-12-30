using System.Formats.Tar;
using System.Text;
using DomusMind.Node.Execution;

namespace DomusMind.Node.Tests.Execution;

public sealed class RepositoryArchiveTests
{
    [Fact]
    public void Actual_archive_contents_are_read_without_extracting_paths_onto_the_host()
    {
        var source = RepositorySnapshotTests.Source();
        var archive = Archive(File("./src/example.js", "changed\n"), File("./src/new.js", "new\n"));
        var files = RepositoryArchive.Read(archive, source);
        files.Select(f => f.Path).Should().Equal("src/example.js", "src/new.js");
        files[0].Content.Should().Be("changed\n");
    }

    [Fact]
    public void Empty_regular_files_are_valid_source_and_are_not_mistaken_for_missing_files()
    {
        var files = RepositoryArchive.Read(Archive(File("src/example.js", "")), RepositorySnapshotTests.Source());
        files.Should().ContainSingle().Which.Content.Should().BeEmpty();
    }

    [Theory]
    [InlineData("../outside")]
    [InlineData("/src/example.js")]
    [InlineData(".git/config")]
    [InlineData("src/unapproved.js")]
    public void Unexpected_or_traversing_files_are_rejected_without_host_extraction(string path)
    {
        Action read = () => RepositoryArchive.Read(Archive(File(path, "bad")), RepositorySnapshotTests.Source());
        read.Should().Throw<InvalidDataException>();
    }

    [Fact]
    public void Links_duplicates_oversized_and_invalid_utf8_files_are_rejected()
    {
        var source = RepositorySnapshotTests.Source();
        var link = new GnuTarEntry(TarEntryType.SymbolicLink, "src/example.js") { LinkName = "/etc/passwd" };
        Action linked = () => RepositoryArchive.Read(Archive(link), source);
        Action duplicate = () => RepositoryArchive.Read(Archive(File("src/example.js", "one"), File("src/example.js", "two")), source);
        Action tooLarge = () => RepositoryArchive.Read(Archive(File("src/example.js", new string('a', 16385))), source);
        var invalid = new GnuTarEntry(TarEntryType.RegularFile, "src/example.js") { DataStream = new MemoryStream([0xff]) };
        Action invalidText = () => RepositoryArchive.Read(Archive(invalid), source);
        linked.Should().Throw<InvalidDataException>();
        duplicate.Should().Throw<InvalidDataException>();
        tooLarge.Should().Throw<InvalidDataException>();
        invalidText.Should().Throw<InvalidDataException>();
    }

    [Fact]
    public void Truncated_or_missing_archives_cannot_be_mistaken_for_a_complete_empty_workspace()
    {
        var archive = Archive(File("src/example.js", "present"));
        Action empty = () => RepositoryArchive.Read(ReadOnlyMemory<byte>.Empty, RepositorySnapshotTests.Source());
        Action truncated = () => RepositoryArchive.Read(archive.AsMemory(0, archive.Length - 512), RepositorySnapshotTests.Source());
        empty.Should().Throw<InvalidDataException>();
        truncated.Should().Throw<InvalidDataException>();
    }

    [Fact]
    public void Data_hidden_after_an_archive_end_marker_is_refused()
    {
        var first = Archive(File("src/example.js", "present"));
        var second = Archive(File("src/new.js", "hidden"));
        Action hidden = () => RepositoryArchive.Read(first.Concat(second).ToArray(), RepositorySnapshotTests.Source());
        hidden.Should().Throw<InvalidDataException>();
    }

    private static GnuTarEntry File(string path, string content) => new(TarEntryType.RegularFile, path)
        { DataStream = new MemoryStream(Encoding.UTF8.GetBytes(content)) };

    private static byte[] Archive(params TarEntry[] entries)
    {
        using var stream = new MemoryStream();
        using (var writer = new TarWriter(stream, TarEntryFormat.Gnu, leaveOpen: true))
            foreach (var entry in entries) writer.WriteEntry(entry);
        return stream.ToArray();
    }
}
