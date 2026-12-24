namespace DomusMind.ArchitectureTests;

/// <summary>
/// Obligations of ADR-0024 whose subject does not exist yet. Recorded as skipped tests so the gap is visible
/// and the test is written when the code lands.
/// </summary>
public sealed class DeferredObligationTests
{
    [Fact(Skip = "Gap: needs the request pipeline and logging marker decorator of ADR-0025; no such code exists yet.")]
    public void Marker_text_sent_through_a_request_appears_in_no_log_or_trace()
    {
    }

    [Fact(Skip = "Gap: needs the removal ledger content of ADR-0027; no module has removable content yet.")]
    public void Every_module_with_removable_content_reconciles_against_the_removal_ledger()
    {
    }
}
