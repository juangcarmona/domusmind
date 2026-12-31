# Background document synopsis

PDF uploads from the web and admitted Telegram imports queue a synopsis in the same transaction that commits the immutable original. Replacement queues a new file-bound synopsis. Original retrieval and content indexing do not wait for inference. The current family originals are backfilled by the additive migration; existing private originals are not backfilled. Newly uploaded private PDFs retain their private policy throughout processing and delivery.

The description is at most 240 characters. Current document managers can edit it; a retry cannot overwrite a manual correction. Reads and metadata search use DocumentAccess, including the independent recovery ledger. Editing supplies the expected document, file and synopsis versions. Replacement hides the earlier description, permission narrowing during generation discards its result, and deletion purges descriptions and fences late work. A restored older database remains subject to the current independent ledger.

Native text is used when all pages have sufficient text and no images. Otherwise all pages are rendered to PNG at up to 960 pixels per side. Input limits are eight complete pages, 64 KiB text, 1 MiB per PNG and 4 MiB total decoded images. There is a 75-second attempt budget and 15 seconds per renderer process. Poppler is installed in the application image; native-host deployments need the `pdftoppm` executable on PATH. The existing parser-containment debt is not resolved by these limits.

## Configuration

The local chat model of the installation writes the synopsis; there is no separate service or credential. Two settings are needed:

- `Models:ChatModel` (`MODEL_CHAT_MODEL`) names a model served by an endpoint of kind `Local`. Documents are never sent to an endpoint of another kind.
- `Documents:NativeAssistanceEnabled` (`DOCUMENTS_NATIVE_ASSISTANCE_ENABLED`) turns on synopses and answers from documents. It is off by default.

Image-only documents need a model that accepts images. When the model is disabled, not local or does not answer, the synopsis is reported as unavailable, and its durable work can resume after configuration or restart. Original retrieval and manual description stay available.

## Processing states

Each worker claim receives a fresh two-minute lease and atomically advances the synopsis version. Finalization must match that exact claim version; an expired owner cannot publish over a later claim, even when the file is unchanged.

The synopsis has its own pending, processing, ready, unavailable, unreadable, too_large and stale states. A lease is recoverable after two minutes; transient unavailability retries with backoff up to fifteen minutes. Complete coverage and unreadable content are explicit. The description never marks the content index ready, changes document permissions, establishes an Asset association or becomes quoted source text. Library metadata search covers title and description.
