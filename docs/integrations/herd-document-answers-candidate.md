# Herd document answers

The authenticated Documents screen can ask across the reader's indexed PDFs or narrow the request to one current PDF. DomusMind calls the restricted Yaker reader, sends bounded excerpts over mTLS and renders literal quotes with local page and revision links. It checks every excerpt's revision and the current member's access again after inference. With no eligible evidence, DomusMind returns insufficient evidence without calling Herd. Search and download retain their existing paths. The current wire request has no household civil date. For a relative date such as “today”, the UI asks for a specific date without calling the providers.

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

Run the question and Herd client tests in `DomusMind.Infrastructure.Tests` with a disposable Linux PostgreSQL database. The mobile browser fixture in `household-onboarding.e2e.ts` exercises the answer, insufficient evidence, outage and scope changes with controlled responses. A connected pilot check needs the separately admitted Herd listener and the restricted Yaker runtime. See [ADR-0021](../architecture/09-architecture-decisions/ADR-0021-compose-answers-from-authorized-document-evidence.md).

## Telegram group pilot

Document answers can replace passage listings in one separately enrolled Telegram group. Default behavior is unchanged. The fixed UUIDs below are for synthetic qualification. Use the current verified pairing and generation, and enroll that pairing in Herd with the distinct `telegram-group` kind and `document-answer` purpose. The proposed family experience uses one settings card to explain and approve the capability for the verified household group. Personal document questions grant no group capability.

```text
Telegram__DocumentGroupSearchEnabled=true
Telegram__DocumentGroupAnswers__Enabled=true
Telegram__DocumentGroupAnswers__HouseholdId=<household UUID>
Telegram__DocumentGroupAnswers__PairingId=<pairing UUID>
Telegram__DocumentGroupAnswers__PairingGeneration=<verified generation>
```

The existing document sharing and reader grants still determine the searchable revisions. The producer uses the resolved pairing UUID, sends bounded excerpts and checks every supplied revision again after inference. The outbox checks that evidence, the current verified audience and the local group enrollment before each send. A relative date prompts for a concrete date before either provider. An unavailable processor yields a short availability message and a link to Documents.

The [group wire fixture](https://github.com/juangcarmona/herd/blob/6497f3b4e20d807c8fdc4d1555fb9850781b6463/tests/fixtures/herd-document-answers-telegram-group-v1.json) retains `herd-documents/1` and the personal browser contract. The document-answer producer and delivery tests use disposable PostgreSQL and a fake Telegram transport.
