# 1036. The documentation site's launcher is the toolchain's site.mjs, copied byte for byte

- **Status:** Accepted
- **Date:** 2026-12-07
- **Deciders:** NCode Group
- **Amends:** ADR-1009, for the one Node.js file this repository holds.

## Context

ADR-1009's decision 4 gives this repository no Node.js code. Running the toolchain on this repository's pages needs a
command that finds the toolchain from the main checkout and from a plan's worktree alike. The toolchain ships one,
`fixture/build/site.mjs`, which a library copies into `build/`: `node build/site.mjs <command>` builds, checks, serves
or previews the checkout it is in, with the toolchain beside the main checkout or the one `--toolchain` or
`DOCS_TOOLCHAIN` names (NCodeGroup/docs `CONTRACT.md` section 9 and its ADR-1016, at v0.23.0, read 2026-12-07). It uses
Node.js's built-in modules alone, runs `node` and never a package manager, and writes nothing here.

## Decision

**`build/site.mjs` is the toolchain's `fixture/build/site.mjs` at the release `.github/workflows/docs.yml` pins, byte
for byte, and it is the only Node.js file in this repository.**

A change that takes a toolchain release which changes the launcher copies it again, and nobody edits it here. There is
still no `package.json`, no lockfile and no Astro or Starlight configuration.

## Options considered

- **A PowerShell launcher of this repository's own, with an offline test of its own.** Rejected: it repeats the
  toolchain launcher's rules in another language and drifts from them with each release.
- **Running the toolchain's `scripts/site.mjs` by hand with this checkout's path.** Rejected: every contributor and
  worktree works out the paths.
- **The toolchain's launcher copied byte for byte** (chosen): one launcher for every library, tested where it is
  written.

## Consequences

- `node build/site.mjs build --out <folder>`, `check`, `dev` and `preview` run from any checkout, and `AGENTS.md` and
  `CONTRIBUTING.md` name them.
- The gate runs no test of the launcher, which the toolchain tests.
- A Dependabot pull request that moves the toolchain's pin does not copy the launcher, so a release that changes
  `fixture/build/site.mjs` needs a change here that copies it.
  The docs workflow's launcher job fails such a pull request until the launcher is copied.
- CodeQL already analyzes JavaScript here, for the site's TypeScript helpers, so the launcher adds no language to it.

## References

- [ADR-1009](1009-the-documentation-site-is-narrative-guides-built-by-a-shared-toolchain-outside-this-repository.md):
  the documentation site is narrative guides, built by a shared toolchain outside this repository.
- [#173](https://github.com/NCodeGroup/Buffers/issues/173)
- `https://github.com/NCodeGroup/docs/blob/v0.23.0/CONTRACT.md`
