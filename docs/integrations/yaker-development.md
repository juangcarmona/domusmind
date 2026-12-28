# Yaker development integration

The backend can authenticate to Yaker with Keycloak service credentials and
publish, search, replace and withdraw UTF-8 documents. This is a technical
development pilot with synthetic documents. The current product allows authorization-bound document references in Household Assets. The first release of that capability excludes content upload and binary storage ([FR-ASSETS-REFERENCE-DOCUMENTS](../product/model/requirements/functional/fr-assets-reference-documents.md)); standalone document management remains outside current scope ([CON-PRODUCT-CURRENT-SCOPE](../product/model/requirements/constraints/con-product-current-scope.md)).

## Architecture

The application defines the `IYakerClient` port and its request and response
models under `Application/Abstractions/Integrations/Knowledge`. The
infrastructure implementation owns HTTP, token acquisition and caching. It is
registered from the existing dependency injection entry point when `Yaker:Enabled`
is true. No domain entities, household data, browser tokens or document
controllers are involved in this pilot.

The user sign-in flow and the household's person identity remain separate from
Yaker's machine identity. The two Keycloak clients have independent credentials.
The publisher can submit revisions, poll operations and withdraw sources. The
reader can search. Yaker maps them to the same `domusmind` consumer and a single
`household-documents-dev` domain for synthetic documents. The client always uses
the configured domain and never accepts a caller-supplied destination.

The application must enforce its household access rules before using this port with real data. An Asset Document's metadata and source require explicit document access. A Yaker domain grants access to all documents inside it. Real integration therefore requires an approved mapping that preserves household separation and document-level access, including revocation and withdrawal. Sharing sources with Herd or another application also requires a product decision about access.

## Development setup

The deployment is maintained in [infra.homelab](https://github.com/juangcarmona/infra.homelab)
under `bastion/srv/services/yaker-dev`. It runs a loopback-only Keycloak realm and
Yaker API on Bastion. The local private directory holds `domusmind-yaker.env`.
That file is generated from the deployment and provides the following settings:

| Setting | Purpose |
| --- | --- |
| `Yaker__Enabled` | Enable the backend adapter |
| `Yaker__BaseUrl` | Operator-configured Yaker API base URL |
| `Yaker__TokenEndpoint` | Keycloak token endpoint for the development realm |
| `Yaker__Domain` | Domain containing the synthetic documents |
| `Yaker__Publisher__ClientId` and `Yaker__Publisher__ClientSecret` | Service credentials for writing |
| `Yaker__Reader__ClientId` and `Yaker__Reader__ClientSecret` | Service credentials for reading |

The adapter accepts HTTPS endpoints or HTTP on loopback. It disables redirects
on both HTTP clients, keeps tokens in memory with separate expiry times and
does not pass client secrets to Yaker or the browser.

To run the live integration from the DomusMind checkout on Bastion:

```bash
set -a
. "$HOME/.local/share/homelab-yaker/development/domusmind-yaker.env"
set +a
DOMUSMIND_YAKER_LIVE_TEST=1 dotnet test \
  tests/backend/DomusMind.Infrastructure.Tests/DomusMind.Infrastructure.Tests.csproj \
  --filter FullyQualifiedName~YakerLiveIntegrationTests
```

The test uses the real backend adapter and the development Keycloak and Yaker
instances. It requires loopback URLs and the dedicated development domain. It
publishes a unique synthetic source, waits for indexing, searches by words and
meaning, replaces the source and withdraws it. It also checks denial of a
missing token, a writer's search, a reader's publication and search of an
ungranted domain. It is skipped in ordinary test runs.

On 21 December 2026 the full DomusMind solution built with zero errors and its
ordinary test suite passed 869 tests with four skipped. The live integration
test then passed against actual Keycloak 26.8.3 and Yaker on Bastion. Existing
NuGet vulnerability warnings remain in dependencies unrelated to the change.

The next product step is to agree the document workflow, household visibility
and source references, then connect it to the adapter. The technical pilot
does not establish general search relevance.
