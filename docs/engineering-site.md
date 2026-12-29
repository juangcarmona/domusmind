# Engineering site

The Engineering site is a static GitHub Pages publication, independent of the
Azure Static Web Apps deployment for [domusmind.org](https://domusmind.org/).
Its source content is generated from the repository on every relevant push to
`main` and from a manual workflow run.

## Published sections

- `/` is an engineering landing page using the public site's typography,
  lavender palette, brand mark and responsive spacing. It links to technical
  documentation and does not reuse marketing copy.
- `/architecture/` is a self-contained ArcShape snapshot generated from
  `docs/architecture/`, including the decision records in section 09. Mermaid diagrams are
  rendered to inline SVG; the output has no runtime dependency on the source
  repository or external assets. Architecture Markdown displays PNG previews;
  their editable Mermaid sources and content hashes are checked with
  `node scripts/architecture-diagrams.mjs --check`. To regenerate previews, run
  `node scripts/architecture-diagrams.mjs` in a browser-capable environment.
- `/model/` copies `.product/generated/explorer.html` to `model/index.html`.
  It shows where each artifact is cited and the recorded results of the browser and
  backend tests, whose evidence documents are published beside it in `model/evidence/`.
  See [Product evidence](#product-evidence).
  It uses the root lockfile’s ProductShape CLI, shared with `product-snapshot.yml`,
  which copies the same entry point to `domusmind-product-snapshot.html` for download.
- `/e2e/` contains the browser journey report index, a stable latest URL, and
  bounded history. See [Browser end-to-end reports](engineering-e2e.md) for
  the selected journeys, evidence and retention policy.

`tools/static-site/static-site.mjs` restores files listed in the current
`site-manifest.json`, builds the landing page, and writes a new manifest for the
combined site. This lets later site sections, such as nightly browser reports,
be updated without replacing the other published sections. The workflow uses a
single non-cancelling publisher concurrency group; it needs only GitHub's Pages
deployment token and short-lived OIDC token, not a stored publishing secret.
The restored generated `/architecture/` section is removed immediately before
ArcShape rebuilds it, so a previous reader format cannot block regeneration.

## Product evidence

`tools/product-evidence/` connects the test runs with the product definition:

- `evidence.mjs` turns the browser report and the backend `.trx` files into PDaC
  evidence documents. A sidecar cites from a whole test file, so the file passes only
  when all its tests pass. Only a citation of an example (`SB-…`), or of one scenario
  by its anchor, counts. ProductShape applies a citation of a whole requirement to all
  its scenarios without an id, and one test would make them all look checked.
- `compare.mjs` compares the definition and its citations with the base branch:
  what the accepted model changes, what a live Product Change proposes, and how many
  documents, code files and tests cite each artifact.
- `coverage.mjs` shows each use case that the change touches: its Structured
  Behaviours, how many a test cites and how many pass, and its rules cited in code. It
  also lists the tests that cite what changed. Terms and contexts do not select a use
  case, because they would select almost all of them.
- `comment.mjs` keeps one comment on the pull request. `product-snapshot.yml` writes
  the comparison, and `engineering-site.yml` adds the coverage of the same commit.
- `collect-backend.sh` waits for `backend-ci` and downloads its results. `build.sh` puts
  everything together. When the backend tests do not run for a commit, it uses the
  published results, and the report names the commit they belong to.

To record what a test checks, cite the example from its sidecar:
`npx prodshape cite --id SB-LISTS-CHECK-ITEM --to <test file>`. Cite it only when the
test checks every outcome that the example states. A `Behaviours` folder under
`tests/backend/` holds end-to-end tests: they use only the API of the composed
application, on PostgreSQL. None of this blocks a merge.

## One-time GitHub setup

In repository **Settings → Pages**, select **GitHub Actions** as the build and
deployment source. The first successful run publishes the site at the base URL
provided by `actions/configure-pages`; all generated links honor that base path.
The publisher workflow can also be run from **Actions → engineering-site → Run
workflow** to initialize or refresh the publication.

The `engineering-site` workflow validates utility tests and generates both
snapshots during pull requests. It also runs the selected browser journey in an
ephemeral composed environment; only pushes to `main`, nightly runs and manual
runs deploy.
The public marketing site's Azure workflow and deployment credential are not
used by this publisher.
