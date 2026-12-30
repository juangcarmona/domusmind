# DomusMind documentation

Each kind of truth has one home.

| Home | Holds | Changes through |
| --- | --- | --- |
| [`product/`](product/README.md) | Household actors, journeys, use cases, rules, terms, lifecycles, structured behaviours and requirements (ProductShape) | A Product Change under `product/changes/`, validated with `prodshape validate` |
| [`design/`](design/README.md) | UI guidance for each surface and the public site, subordinate to the product model | Ordinary edits |
| [`architecture/`](architecture/README.md) | How the system realises the product: arc42, twelve sections | Ordinary edits; product-dependent statements cite the model |
| [Architecture section 09](architecture/09-architecture-decisions/README.md) | Architecture decision records | One collection, renumbered from ADR-0001 on 23 December 2026; superseded and never-accepted records are in its `archive/` |
| [`devops.md`](devops.md) | Versioning, release, CI workflows and required checks | Ordinary edits |

Behaviour lives in the product model, and end-to-end tests cite it. The specs that remain in [`openspec/specs/`](../openspec/specs) are being retired area by area ([#612](https://github.com/juangcarmona/domusmind/issues/612)). The Product Explorer is attached to every run of the `product-snapshot` workflow.

## History

Until October 2026 the documentation was hand-written under numbered folders (`docs/00_product` to `docs/09_roadmap`). It was recovered into the product model, arc42 and ADRs, then retired; commit `623ce92` is the last one that contains all of it. The model's `provenance` fields and some OpenSpec notes still name those original paths.

The specs of Lists, Tasks, Areas and Meals were retired on 29 December 2026, and the ones of Family, Auth, Calendar and the web app a day later. The last commit that contains each one is `d66701ea` for Lists, `ddd5a556` for Tasks, `e46d335b` for Areas, `6a76d977` for Meals, `205b5023` for Family and Auth, `095da9e1` for Calendar, and `56242212` for the web app. The `provenance` fields and the notes of the model still name it as the source from which they were recovered.
