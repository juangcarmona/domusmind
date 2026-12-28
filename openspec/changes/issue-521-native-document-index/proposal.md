# Connect the native index to household PDFs

<!-- pdac-scope: none reason="The product citations are in the linked spec delta." -->

[Issue #521](https://github.com/juangcarmona/domusmind/issues/521) connects Documents to the Knowledge module for current, admitted PDF revisions. Documents resolves the caller's household and membership and supplies the authorized revisions. Knowledge extracts the admitted PDF, indexes its passages and returns the owning source, revision and page.

The Documents module's durable admission remains the source for discovery. The Platform queue deduplicates extraction work and gives it independent claims. An index rebuild starts a fresh generation so current admissions are discovered again. Document access and the independent deletion ledger apply throughout.

The scope covers the native search API. Existing document UI and Telegram flows move to it through #517.
