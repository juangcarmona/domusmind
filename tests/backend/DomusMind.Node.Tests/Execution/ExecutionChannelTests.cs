using System.Buffers.Binary;
using DomusMind.Node.Execution;

namespace DomusMind.Node.Tests.Execution;

public sealed class ExecutionChannelTests
{
    [Fact]
    public async Task Concurrent_writers_preserve_complete_frames_and_clean_eof_is_distinct_from_a_partial_frame()
    {
        var stream = new MemoryStream();
        await using var channel = new ExecutionChannel(stream);
        await Task.WhenAll(Enumerable.Range(0, 40).Select(i => channel.WriteAsync(new byte[] { (byte)i }, CancellationToken.None)));
        stream.Position = 0;
        var seen = new List<byte>();
        while (await channel.ReadAsync(CancellationToken.None) is { } frame) seen.Add(frame.Single());
        seen.Should().BeEquivalentTo(Enumerable.Range(0, 40).Select(i => (byte)i));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(ExecutionChannel.MaximumFrameBytes + 1)]
    public async Task Invalid_length_is_refused_before_reading_any_payload(int length)
    {
        var header = new byte[4];
        BinaryPrimitives.WriteInt32LittleEndian(header, length);
        await using var channel = new ExecutionChannel(new MemoryStream(header));
        await FluentActions.Awaiting(() => channel.ReadAsync(CancellationToken.None)).Should().ThrowAsync<InvalidDataException>();
        await FluentActions.Awaiting(() => channel.ReadAsync(CancellationToken.None)).Should().ThrowAsync<IOException>();
    }

    [Theory]
    [InlineData(new byte[] { 1, 0 })]
    [InlineData(new byte[] { 3, 0, 0, 0, 1 })]
    public async Task A_truncated_frame_never_allows_the_connection_to_resume(byte[] bytes)
    {
        await using var channel = new ExecutionChannel(new MemoryStream(bytes));
        await FluentActions.Awaiting(() => channel.ReadAsync(CancellationToken.None)).Should().ThrowAsync<EndOfStreamException>();
        await FluentActions.Awaiting(() => channel.WriteAsync(new byte[] { 1 }, CancellationToken.None)).Should().ThrowAsync<IOException>();
    }

    [Fact]
    public async Task An_interrupted_write_poisons_the_channel_instead_of_appending_a_new_header()
    {
        await using var channel = new ExecutionChannel(new FailingPayload());
        await FluentActions.Awaiting(() => channel.WriteAsync(new byte[] { 1 }, CancellationToken.None)).Should().ThrowAsync<IOException>();
        await FluentActions.Awaiting(() => channel.WriteAsync(new byte[] { 2 }, CancellationToken.None)).Should().ThrowAsync<IOException>();
    }

    private sealed class FailingPayload : MemoryStream
    {
        private int writes;
        public override ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken ct = default) =>
            ++writes == 1 ? base.WriteAsync(buffer, ct) : ValueTask.FromException(new IOException("Synthetic interrupted payload."));
    }
}
