### Changed

- The package's release notes link `CHANGELOG.md` and the `changelog.d` entries that no release section holds yet,
  each only where it exists
  ([NCodeGroup/project-template#1454](https://github.com/NCodeGroup/project-template/issues/1454)).
- The project follows project-template v0.213.1: the planning, execution, review and landing commands, prompts and
  skills take the template's changes since v0.212.0, among them a plan format that reads the written `PLAN.md` for
  an empty fenced block and says when a later step breaks an earlier check, `/run-feedback` resolving a landing
  pull request's threads and turning auto-merge off and on once for one the merge queue never took, `/ship-plan`
  linking a follow-up that waits for the plan's merge as blocked, and an issue that waits on an event no issue
  tracks opening with a `Waits on` callout; `.template/Test-Readme.ps1` and `build/Update-Baseline.ps1` read a
  project's `IsPackable` through MSBuild; `.template/Publish-Release.ps1` starts the publishing workflow on a
  re-run after its dispatch failed; `build/Update-PublicApi.ps1` exits 0 when every project builds with its
  updated files, 2 when lines need a hand edit and 1 when a build fails for another reason, and adds the
  `*REMOVED*` line of each shipped entry an experimental ID prefix replaces; `.github/workflows/ci.yml` runs no
  README layout check of its own, since `build/dod.ps1` runs it; `.github/workflows/raise-baseline.yml`'s pull
  request says that a published baseline entry stays; and `.github/workflows/code-review.yml` checks out the
  default branch with its tags, and decision records name the default-branch check that Stop the Line is moving to
  ([ADR-0914](docs/decisions/project-template/0914-an-issue-that-waits-on-an-event-no-issue-tracks-opens-with-a-waits-on-callout.md),
  [ADR-0917](docs/decisions/project-template/0917-the-default-branch-check-reads-workflow-triggers-without-a-package.md),
  [ADR-0918](docs/decisions/project-template/0918-the-default-branch-check-prints-its-state-and-one-line-per-finding.md),
  [ADR-0919](docs/decisions/project-template/0919-a-default-branch-check-that-cant-run-stops-the-line.md),
  [NCodeGroup/project-template#1348](https://github.com/NCodeGroup/project-template/issues/1348),
  [NCodeGroup/project-template#1453](https://github.com/NCodeGroup/project-template/issues/1453),
  [NCodeGroup/project-template#1506](https://github.com/NCodeGroup/project-template/issues/1506),
  [NCodeGroup/project-template#1509](https://github.com/NCodeGroup/project-template/issues/1509),
  [NCodeGroup/project-template#1540](https://github.com/NCodeGroup/project-template/issues/1540)).
