using DomusMind.Modules.Knowledge.Extraction;
using DomusMind.Modules.Knowledge.Indexing;

namespace DomusMind.Knowledge.Tests;

public sealed class PassageChunkerTests
{
    private readonly PassageChunker chunker = new();

    private static ExtractedDocument Document(params (string Place, string Text)[] sections) =>
        new(sections.Select(s => new ExtractedSection(s.Place, s.Text)).ToList());

    [Fact]
    public void A_short_section_is_one_passage_with_its_place()
    {
        var passages = chunker.Chunk(Document(("page 1", "The boiler contract renews in March.")));

        passages.Should().ContainSingle().Which.Should().Be(new PassageDraft("page 1", "The boiler contract renews in March."));
    }

    [Fact]
    public void A_long_section_is_split_at_sentence_ends_into_passages_that_keep_the_place_and_the_order()
    {
        var sentences = Enumerable.Range(1, 60).Select(i => $"Sentence number {i} describes one more detail of the contract.").ToArray();

        var passages = chunker.Chunk(Document(("page 4", string.Join(' ', sentences))));

        passages.Count.Should().BeGreaterThan(1);
        passages.Should().OnlyContain(p => p.Place == "page 4" && p.Text.Length <= PassageChunker.MaxLength);
        passages.Should().OnlyContain(p => p.Text.EndsWith('.'), "a split never cuts a sentence");
        string.Join(' ', passages.Select(p => p.Text)).Should().Be(string.Join(' ', sentences));
    }

    [Fact]
    public void A_single_sentence_longer_than_the_limit_is_cut_at_the_limit()
    {
        var passages = chunker.Chunk(Document(("page 1", new string('a', PassageChunker.MaxLength * 2 + 10))));

        passages.Should().HaveCount(3);
        passages.Should().OnlyContain(p => p.Text.Length <= PassageChunker.MaxLength);
    }

    [Fact]
    public void Blank_sections_produce_no_passage_and_sections_stay_separate()
    {
        var passages = chunker.Chunk(Document(("page 1", "   \n "), ("page 2", "First."), ("page 3", "Second.")));

        passages.Select(p => p.Place).Should().Equal("page 2", "page 3");
    }
}
