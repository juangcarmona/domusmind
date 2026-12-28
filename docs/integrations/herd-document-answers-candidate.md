# Herd document answers

The authenticated Documents screen can ask across the reader's indexed PDFs or narrow the request to one current PDF. DomusMind calls the restricted Yaker reader, sends bounded excerpts over mTLS and renders literal quotes with local page and revision links. It checks every excerpt's revision and the current member's access again after inference. With no eligible evidence, DomusMind returns insufficient evidence without calling Herd. Search and download retain their existing paths. Set `HerdDocumentAnswers__PersonalQuestionsEnabled=false` to hide the personal prototype and disable its API while keeping Telegram document answers available.

The transport follows [Herd's fixture](https://github.com/juangcarmona/herd/blob/99067f42ac6099555a50b13edfd8c731f1608310/tests/fixtures/herd-document-answers-v1.json) at `99067f42ac6099555a50b13edfd8c731f1608310`. The replicated fixture under Infrastructure tests pins the request, reply and bounds. The personal audience is the server-resolved member UUID. The caller never accepts it from the web request.

The document route is off by default. In the isolated pilot, set:

```text
HerdDocumentAnswers__Enabled=true
HerdDocumentAnswers__Endpoint=https://127.0.0.1:17650/family/v1/document-answers
HerdDocumentAnswers__TrustCertificateFile=/run/herd-documents/ca.pem
HerdDocumentAnswers__ClientCertificateFile=/run/herd-documents/domusmind.pem
HerdDocumentAnswers__ClientPrivateKeyFile=/run/herd-documents/domusmind.key
```

Keep the Documents pilot and Yaker restricted reader configured for the same synthetic household. Mount the dedicated trust and client files read-only, with private file permissions. Herd must enroll the exact leaf, household and member with the document-answer purpose. The Agenda and Lists specialist uses separate configuration and grants.

Run the question and Herd client tests in `DomusMind.Infrastructure.Tests` with a disposable Linux PostgreSQL database. The mobile browser fixture in `household-onboarding.e2e.ts` exercises the answer, insufficient evidence, outage and scope changes with controlled responses. A connected pilot check needs the separately admitted Herd listener and the restricted Yaker runtime. See archived [ADR-0021](../architecture/09-architecture-decisions/archive/ADR-0021-compose-answers-from-authorized-document-evidence.md).

## Telegram group pilot

In Settings → Telegram, a household manager can enable or disable **Family documents in Telegram** for the verified group. The setting starts off. Approval is saved for the current pairing and audience. Re-pairing or a change to the verified audience requires new approval. Previously qualified pinned consent settings no longer confer group access. Personal document questions grant no group capability.

The card discloses saving and indexing PDFs attached by linked group members. Earlier answers-only decisions leave intake off until a manager approves the new scope. Following approval and with `Telegram__DocumentImportEnabled=true`, a linked member can attach an eligible PDF directly or deliberately forward one. An explicit private-save caption on an original PDF still saves privately. A forwarded caption supplies no command.

The deployment still needs `Telegram__DocumentGroupSearchEnabled=true`, the local document processor settings above and the private workload credential. Herd independently admits the exact household and pairing with the `telegram-group` kind and `document-answer` purpose. The family setting does not configure this workload policy. An unenrolled pairing fails closed.

The existing document sharing and reader grants still determine the searchable revisions. The producer uses the resolved pairing UUID, sends bounded excerpts and checks every supplied revision again after inference. The outbox checks that evidence, the current verified audience and the saved approval's revision before each send. Disabling and enabling again cannot release a reply admitted under the previous approval. DomusMind resolves relative days such as “today” and “tomorrow” using the configured household time zone before calling Yaker or Herd. An unsupported period or a missing or invalid zone prompts for a concrete date. The Herd request schema is unchanged.

The [group wire fixture](https://github.com/juangcarmona/herd/blob/6497f3b4e20d807c8fdc4d1555fb9850781b6463/tests/fixtures/herd-document-answers-telegram-group-v1.json) retains `herd-documents/1` and the personal browser contract. The document-answer producer and delivery tests use disposable PostgreSQL and a fake Telegram transport.
