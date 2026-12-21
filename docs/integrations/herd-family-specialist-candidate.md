# Candidate Herd specialist transport

The optional DomusMind client targets [Herd PR #71](https://github.com/juangcarmona/herd/pull/71) at
`d7d06b597efe1f84a4ecd29e8131ae819a24b5d5`. It submits an explicit specialist question over an
already-authorized Agenda or shared-list projection. The producer owns the decision to call Herd
and revalidates the live audience, consent and source before delivery. The receiver, normal
Agenda and list queries, scheduled publication and its occurrence state stay in DomusMind.

The client sends one JSON POST to `/family/v1/synthesize`, with protocol `herd-family/1`,
verified pairing and household UUIDs, a fresh request correlation and a UTC issuance time.
The machine identity is a dedicated client certificate. The request size cap is 16 KiB, with
at most twenty projected rows. The reply must match the request UUID, attribution, status
and the exact values of rows in that projection. The selected text uses the current Herd
formatter for this candidate revision. Invalid or unavailable responses resolve to the
producer's separately authorized direct view. The client does not retry and logs only request
correlation and transport outcome. This candidate uses no operator token.

## Private configuration and verification

Set `HerdFamily__Enabled=true` only in an authorized specialist environment. Set
`HerdFamily__Endpoint` to the exact private HTTPS endpoint and mount the dedicated CA, client
certificate and private key under `HerdFamily__TrustCertificateFile`,
`HerdFamily__ClientCertificateFile` and `HerdFamily__ClientPrivateKeyFile`, respectively.
On Linux these must be private regular files. Validate the server SAN and its chain against that
CA. Install the exact client leaf fingerprint, household UUID, verified pairing UUID and allowed
operations on the Herd side. Synchronize clocks and keep Herd's replay store. Rotate certificates
through the private mount, with the corresponding policy change on Herd. Removing the
Herd grant revokes the specialist route independently of direct DomusMind reads.

Build the synthetic fixture consumer from this checkout, then run Herd's own fixture from its
checkout. It issues synthetic certificates and uses only loopback.

```bash
dotnet build scripts/herd-family-fixture-consumer.cs --output /tmp/domusmind-herd-fixture
# In Herd at d7d06b597efe1f84a4ecd29e8131ae819a24b5d5
env -u TMPDIR PYTHONPATH=tests python3 tests/test_family_channel_integration.py \
  --consumer dotnet /tmp/domusmind-herd-fixture/herd-family-fixture-consumer.dll
```

The proposed producer decision and any connected exercise with a real household require the
corresponding acceptance. See the [Herd runtime contract](https://github.com/juangcarmona/herd/blob/d7d06b597efe1f84a4ecd29e8131ae819a24b5d5/docs/architecture/06-runtime-view/family-specialist-evidence.md).
