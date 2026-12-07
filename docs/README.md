# Documentation

The documents that describe NCode.Buffers: what it decided, how larger work is designed, and the contracts it
offers. Every document in `docs/` has a line here.

## What Lives Where

- [decisions/](decisions/README.md): architecture decision records, one short file per decision, with the project
  template's own decisions in [decisions/project-template/](decisions/project-template/README.md).
- [designs/](designs/_template.md): design documents for work bigger than one plan, started from
  [designs/_template.md](designs/_template.md). Each keeps its status current, and its decisions become records in
  `decisions/` as its phases land.
- [site/](site/index.mdx): the content of the documentation site, its pages as `.mdx` files and its settings in
  `site.config.json`. The shared toolchain in [NCodeGroup/docs](https://github.com/NCodeGroup/docs) builds it
  ([ADR-1009](decisions/1009-the-documentation-site-is-narrative-guides-built-by-a-shared-toolchain-outside-this-repository.md)),
  and the samples its pages show are tests in `tests/NCode.Buffers.Site.Tests`
  ([ADR-1010](decisions/1010-site-samples-are-compiled-tests-in-a-project-of-their-own-included-by-key-when-the-site-is-built.md)).
  `.github/workflows/docs.yml` builds the site on every pull request and publishes it from every push to the default
  branch to <https://buffers.ncode.io/>
  ([ADR-1025](decisions/1025-the-documentation-site-is-published-to-github-pages-from-the-default-branch.md),
  [ADR-1026](decisions/1026-the-documentation-site-is-served-at-buffers-ncode-io.md)).
  `build/Test-SiteEvidence.ps1` checks the evidence the pages cite and the API map against `PublicAPI.Shipped.txt`, and
  `build/Update-ReviewChecklist.ps1` keeps the review checklist in step with the guides that the `requiredHeadings`
  rule of `site.config.json` holds to a Checklist section.
  `build/site.mjs`, the toolchain's launcher copied byte for byte
  ([ADR-1036](decisions/1036-the-documentation-sites-launcher-is-the-toolchains-site-mjs-copied-byte-for-byte.md)),
  builds, layout-checks and serves the site locally, with the toolchain cloned beside the main checkout.
- [replies.md](replies.md): the standard replies to people outside the project, for declining an issue, closing a pull
  request and answering a claim, which the maintainers post word for word.
- [metrics.md](metrics.md): the metrics and traces catalog, every meter, instrument, attribute, activity source and
  span the project defines, which dashboards and alerts are built against.
- [api-compatibility.md](api-compatibility.md): how the public API of the published packages evolves and is checked,
  and how the package validation baseline is kept.
- [best-practices-badge.md](best-practices-badge.md): the OpenSSF Best Practices registration, its badge and what the repository adds beyond the passing level.
- [best-practices-criteria.md](best-practices-criteria.md): every OpenSSF Best Practices criterion of the three levels,
  with the answer to expect, its evidence and the prompts that register the project and update its answers; the
  template owns it.
- [architecture.md](architecture.md) and [assurance-case.md](assurance-case.md): the components and the rules the design
  keeps, and why the design meets its security requirements.

## Rules

- A document changes in the same pull request as the code it describes. A pull request that changes a documented
  behavior, contract or procedure and leaves its document unchanged is incomplete.
- A document claims only what is built. Planned work is named with the issue that tracks it, never described as if it
  existed.
- A document links to a decision record rather than restating its reasoning, so the reasoning has one home.
- A new document gets a line in this index, in the same change.
