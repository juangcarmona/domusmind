# Background document synopsis

PDF uploads from the web and admitted Telegram imports queue a synopsis in the same transaction that commits the immutable original. Replacement queues a new file-bound synopsis. Original retrieval and Yaker index work do not wait for inference. The current family originals are backfilled by the additive migration; existing private originals are not backfilled. Newly uploaded private PDFs retain their private policy throughout processing and delivery.

The description is at most 240 characters. Current document managers can edit it; a retry cannot overwrite a manual correction. Reads and metadata search use DocumentAccess, including the independent recovery ledger. Editing supplies the expected document, file and synopsis versions. Replacement hides the earlier description, permission narrowing during generation discards its result, and deletion purges descriptions and fences late work. A restored older database remains subject to the current independent ledger.

Native text is used when all pages have sufficient text and no images. Otherwise all pages are rendered to PNG at up to 960 pixels per side. Input limits are eight complete pages, 64 KiB text, 1 MiB per PNG and 4 MiB total decoded images. There is a 75-second attempt budget and 15 seconds per renderer process. Poppler is installed in the application image; native-host deployments need the `pdftoppm` executable on PATH. The existing parser-containment debt is not resolved by these limits.

## Private local inference configuration

Configure the independent `HerdDocumentSynopsis` block in the protected backend configuration:

```json
{
  "HerdDocumentSynopsis": {
    "Enabled": false,
    "Endpoint": "https://HERD_PRIVATE_HOST:17651/family/v1/document-synopsis",
    "TrustCertificateFile": "/run/herd-documents/ca.pem",
    "ClientCertificateFile": "/run/herd-documents/domusmind.pem",
    "ClientPrivateKeyFile": "/run/herd-documents/domusmind.key"
  }
}
```

Use the real private host and certificate SAN; never disable TLS verification. This operation is distinct from document answers and does not inherit their audience grants. The paired Herd revision must enable `documentAnswers.enableSynopsis` and independently enroll the exact certificate/household with purpose `document-synopsis`, audience kind `document-worker` and audience ID equal to the household ID. It uses the approved local Qwen profile and shared admission without tools or cloud fallback.

Herd enforces the configured Shepherd input and reservation budgets as well as the wire limits. The existing maximum configurable model input is 192,000 bytes; PNG base64 and prompt overhead count toward it. The connected synthetic two-page case is qualified with this limit. A larger payload receives 413 and becomes `too_large`, rather than retrying indefinitely or enlarging operator budgets. Original retrieval and manual description stay available. Disabled or unavailable inference is reported as unavailable; its durable work can resume after configuration/restart.

Each worker claim receives a fresh two-minute lease and atomically advances the synopsis version. Finalization must match that exact claim version; an expired owner cannot publish over a later claim, even when the file is unchanged.

The synopsis has its own pending, processing, ready, unavailable, unreadable, too_large and stale states. A lease is recoverable after two minutes; transient unavailability retries with backoff up to fifteen minutes. Complete coverage and unreadable content are explicit. The description never marks a Yaker index ready, changes document permissions, establishes an Asset association or becomes quoted source text. There is no Yaker wire-contract change in this increment; library metadata search covers title and description.

## Synthetic connected qualification

`tools/DocumentSynopsis.Qualification` resolves the actual PDF input reader and private HTTP client through dependency injection. Publish it, then run it in the candidate application image against an isolated Herd listener with a temporary synthetic enrollment. Supply only a synthetic PDF, a mode-0600 configuration with `Qualification:FamilyId` and the private client block, and an expected phrase that is checked locally after inference:

```bash
dotnet publish tools/DocumentSynopsis.Qualification -c Release -o /PRIVATE/qualification
dotnet /PRIVATE/qualification/DocumentSynopsis.Qualification.dll \
  /PRIVATE/synthetic-consumer.json /PRIVATE/synthetic.pdf "expected phrase"
```

For container qualification mount those files read-only, use a temporary writable `/tmp`, and retain the existing non-root UID, dropped capabilities and approved local networking. The helper emits only the synthetic synopsis and qualification metadata; it is not an ingestion or production administration command. It does not enroll a production household or start a Telegram receiver.

The publication candidate includes the additive migration, container renderer and both client/server changes. Apply and qualify the Herd operation and exact workload enrollment before enabling the DomusMind client. Keep deployment under the platform release owner's approval; this source change does not enable any installed service. On rollback, disable the optional client first. Keep original files, permissions and the independent deletion ledger; retain the additive metadata table for a compatible application rollback rather than down-migrating production data.
