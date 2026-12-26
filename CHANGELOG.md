# Changelog

All notable changes to this project are documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.1.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [5.10.0] - 2026-12-24

### Added

- `BufferFactory.CreateString` creates a string of a known length that a callback writes in place through a
  `FixedSpanBufferWriter<char>`, with the new `WriterAction<TState>` delegate; a short write throws, and a failed
  write is zeroed ([#224](https://github.com/NCodeGroup/Buffers/issues/224)).
- `LengthPrefixed` frames a value as its four-byte big-endian length and its bytes, for text as strict UTF-8, into any
  buffer writer, ref structs included, or an `IncrementalHash`, and gives the frame's size
  ([#223](https://github.com/NCodeGroup/Buffers/issues/223)).
- `BufferWriter.Write` copies a span into any buffer writer with one `GetSpan` and one `Advance`, and
  `BufferWriter.WriteWithGrowth` retries a `Try…` call, the new `TryWriteFunc<TState>` delegate, in a larger span
  until it fits, zeroing each span that was too small ([#222](https://github.com/NCodeGroup/Buffers/issues/222)).
- `BufferFactory.RentOrStack` uses a caller's stack buffer when the length fits and rents otherwise, and returns a
  `ScratchSpanLease<T>` that zeroes the span on dispose when it is sensitive
  ([#221](https://github.com/NCodeGroup/Buffers/issues/221)).

## [5.9.0] - 2026-12-24

### Added

- `BinaryTextEncoding.CreateRandomSecret` makes random bytes and returns their text in a format as a `Secret<char>`,
  which never becomes a `string`, and `BinaryTextEncoding.CreateRandomString` returns it as a `string` for text that
  is not secret, such as a nonce; `BinaryTextEncoding.TryCreateRandom` and `TryCreateRandomUtf8` write it into a
  caller's `Span<char>` or, as UTF-8, `Span<byte>`. Each zeroes the random bytes before it returns or throws
  ([#218](https://github.com/NCodeGroup/Buffers/issues/218)).

### Changed

- The project follows project-template v0.227.0: the planning, execution, review and landing commands, prompts and
  skills take the template's changes since v0.213.1, among them outside plans that name another repository on a
  `Target:` line and land through a draft pull request there, `/plan-fable` sizing the work before Fable designs it,
  and `/run-issues`, `/run-issues-all-in`, `/run-feedback` and `/run-epic` reading the default branch's runs and
  workflows for Stop the Line with `.template/check-default-branch.mjs`; `.template/apply-plan-step.mjs` applies a
  plan's step as an executor reads it, `.template/read-skill.mjs` gives a Copilot skill split into parts as one text
  and each update writes `.template/template-owned.txt`; `.template/check-markdown.mjs` fails a list item that only
  links a decision record, so each such item in `docs/decisions/` names its record's title; the state script prints
  `in-pre-release: yes` or `no` for the line it computes; and `.devcontainer/Dockerfile` says its base image names
  its own Ubuntu release
  ([ADR-0918](docs/decisions/project-template/0918-the-default-branch-check-prints-its-state-and-one-line-per-finding.md),
  [ADR-0919](docs/decisions/project-template/0919-a-default-branch-check-that-cant-run-stops-the-line.md),
  [ADR-0920](docs/decisions/project-template/0920-an-outside-plan-commits-in-its-targets-clone-and-lands-through-a-draft-pull-request.md),
  [ADR-0922](docs/decisions/project-template/0922-plan-fable-sizes-the-work-before-fable-designs-it-and-keeps-a-stopped-runs-design-on-the-issue.md),
  [ADR-0923](docs/decisions/project-template/0923-the-state-script-names-its-computed-pre-release-line-in-pre-release.md),
  [ADR-0924](docs/decisions/project-template/0924-a-dev-containers-base-names-its-own-ubuntu-release-never-the-runners.md),
  [NCodeGroup/project-template#1287](https://github.com/NCodeGroup/project-template/issues/1287),
  [NCodeGroup/project-template#1308](https://github.com/NCodeGroup/project-template/issues/1308),
  [NCodeGroup/project-template#1544](https://github.com/NCodeGroup/project-template/issues/1544),
  [NCodeGroup/project-template#1559](https://github.com/NCodeGroup/project-template/issues/1559)).
- The project follows project-template v0.234.0: the planning, execution, review and landing commands, prompts and
  skills take the template's changes since v0.227.0, among them a pull request description that names each issue
  its plan leaves open, `/replan-step` recording a renumbered step under its new number, `/ship-plan` rewriting a
  stale `Protected paths changed:` list, `/run-issues`, `/address-feedback` and `/continue-plan` reading every page
  of a pull request's threads and comments, and the Copilot skills of `/plan-issue` and `/plan-bugfix` read from
  more parts; `.template/Update-Project.ps1` reads a relative `-TemplateClone`, and `Get-Help` shows its help
  again; `.template/apply-plan-step.mjs` fails on an edit it can't read; `.template/Publish-Release.ps1` reads the
  repository's address again after a passing GitHub fault; `.github/workflows/code-review.yml` runs NCode Review
  v1.9.0; and `docs/api-compatibility.md` says how a local pack proves the baseline and how a restore recovers
  from NU1102 right after a release
  ([ADR-0925](docs/decisions/project-template/0925-an-outside-plans-target-is-the-repository-that-holds-the-storys-files.md),
  [ADR-0926](docs/decisions/project-template/0926-the-baseline-turns-off-approval-settings-that-block-every-merge-in-a-ruleset-of-the-owners.md),
  [NCodeGroup/project-template#1628](https://github.com/NCodeGroup/project-template/issues/1628),
  [NCodeGroup/project-template#1638](https://github.com/NCodeGroup/project-template/issues/1638),
  [NCodeGroup/project-template#1641](https://github.com/NCodeGroup/project-template/issues/1641),
  [NCodeGroup/project-template#1648](https://github.com/NCodeGroup/project-template/issues/1648),
  [NCodeGroup/project-template#1649](https://github.com/NCodeGroup/project-template/issues/1649),
  [NCodeGroup/project-template#1657](https://github.com/NCodeGroup/project-template/issues/1657),
  [NCodeGroup/project-template#1663](https://github.com/NCodeGroup/project-template/issues/1663),
  [NCodeGroup/project-template#1674](https://github.com/NCodeGroup/project-template/issues/1674),
  [NCodeGroup/project-template#1677](https://github.com/NCodeGroup/project-template/issues/1677),
  [NCodeGroup/project-template#1696](https://github.com/NCodeGroup/project-template/issues/1696)).
- Package validation compares each package with the published 5.8.1 package.

## [5.8.1] - 2026-12-18

### Added

- The documentation site's "What it can do" page lists what the package does by task, with the call to use for each
  and the guide that shows it; the landing page leads to it and shows a key turning to zeros, and the encoding
  guide opens with a table from each need to its call.

### Changed

- The documentation site's API map draws every group of the map, including the streams and text builders, the
  secret holder and the metrics, which it left out, and each group opens with a sentence that says what it is for.
- The documentation site's encoding guide sets the tails of its longest paragraphs out as short lines, with each
  decision record on a line of its own.
- The documentation site's guides to building a secret that grows, to reading a secret of unknown length as one span
  and to strict decoding open with a table from each need to its call, as the encoding guide does.
- The documentation site's "What it can do" page says that the package publishes with trimming and native AOT and
  no warning, and where that is checked.
- Package validation compares each package with the published 5.8.0 package.
- `AGENTS.md` says that each `node build/site.mjs` command gets the documentation site's toolchain release of
  Node.js through nvs whenever the `node` on `PATH` is missing or is another release, such as an older default
  ([#198](https://github.com/NCodeGroup/Buffers/issues/198)).
- The project follows project-template v0.212.0: the planning, execution, review and landing commands, prompts and
  skills take the template's changes since v0.208.0, among them a plan format whose dry run runs the plan's setup in
  its copy, `/ship-plan` judging follow-ups also after the merge, and `/run-issues`, `/run-issues-all-in` and
  `/run-feedback` landing a pull request whose plan fixes the failed runs that stopped the line;
  `.template/Test-NestedCalls.ps1` names each call nested in another call's arguments in a change's C# files;
  `build/dod.ps1` takes `-SkipCoverage` and checks the library README layout; `.template/Get-PlanState.ps1` takes
  `-ProtectedPathsList`, which prints the protected paths a branch changes as a Markdown list, and names no pull
  request an earlier plan closed on a branch of the same name; `.github/workflows/raise-baseline.yml` keeps the whole
  history, so the pack of a raise to a new major version can compute its version; and
  `.template/Test-MergeGate.ps1 -Landing` reads the template's own repository's required checks from its ruleset
  ([ADR-0909](docs/decisions/project-template/0909-a-session-on-any-model-starts-plan-fable-which-hands-the-planning-to-a-subagent-on-fable.md),
  [ADR-0910](docs/decisions/project-template/0910-the-templates-javascript-modules-carry-the-templates-copyright-and-license.md),
  [ADR-0911](docs/decisions/project-template/0911-property-tests-use-the-fscheck-package-for-the-projects-xunit-version.md),
  [ADR-0912](docs/decisions/project-template/0912-a-pull-request-whose-plan-fixes-the-failed-runs-lands-while-the-line-is-stopped.md),
  [NCodeGroup/project-template#1182](https://github.com/NCodeGroup/project-template/issues/1182),
  [NCodeGroup/project-template#1202](https://github.com/NCodeGroup/project-template/issues/1202),
  [NCodeGroup/project-template#1230](https://github.com/NCodeGroup/project-template/issues/1230),
  [NCodeGroup/project-template#1238](https://github.com/NCodeGroup/project-template/issues/1238),
  [NCodeGroup/project-template#1330](https://github.com/NCodeGroup/project-template/issues/1330),
  [NCodeGroup/project-template#1338](https://github.com/NCodeGroup/project-template/issues/1338),
  [NCodeGroup/project-template#1353](https://github.com/NCodeGroup/project-template/issues/1353)).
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

## [5.8.0] - 2026-12-13

### Added

- `build/Assert-SiteCodeWraps.ps1`, which `build/gate.ps1` runs, fails a documentation site page with a code block
  that does not wrap its long lines, and `build/Test-SitePageText.ps1` shows that a change of a page's presentation
  kept every word.
- The documentation site's navigation links the API map's terms, and its page for a missing address lists four pages
  to start from.
- The documentation site's API map defines rental, renter, secure pool and view, and each concept page links the first
  use of each term the API map defines ([#188](https://github.com/NCodeGroup/Buffers/issues/188)).
- `build/Test-SitePageText.ps1 -Words` compares each page's words in order across line breaks, so a plan proves
  that a change of presentation that rewraps a paragraph or turns headings into a list kept every word
  ([#191](https://github.com/NCodeGroup/Buffers/issues/191)).
- The package is trim and native AOT compatible: its assembly is marked trimmable and AOT compatible, so the trim,
  single-file and AOT analyzers check every build, and CI publishes a smoke application with `PublishAot` that uses
  the secrets, the buffer writers, the text helpers and the secure pool, with the `Sequence<T>` of its dependency, in
  a native binary.
  ([ADR-1037](docs/decisions/1037-the-package-is-trim-and-native-aot-compatible-checked-by-a-published-smoke-application.md))

### Changed

- The project follows project-template v0.173.0: Claude Code keeps no auto memory, and a lesson no change holds
  goes into an issue in the repository whose files it would change; `build/Install-Dotnet.ps1`,
  `build/Test-DotnetSupport.ps1`, `build/Update-Baseline.ps1` and `.template/Test-ReproducibleBuild.ps1` need
  PowerShell 7.6 or later, as `CONTRIBUTING.md` says; `.template/Test-MergeGate.ps1 -Landing -PullRequest <number>`
  counts the NCode Review approver's approval of the pull request's head where the approver's secret can't be read;
  under `merge: auto` a pull request in the merge queue counts as landing; a report hands work over as one command
  or one decision; `/run-epic` files an epic's lessons in the repositories they change and links a story in another
  repository as `<owner/repo>#<number>`; and the planning commands read an epic's `Autopilot: epic status` comment
  and stop on a story a `/run-epic` run holds
  ([ADR-0090](docs/decisions/project-template/0090-claude-codes-auto-memory-is-off-and-a-lesson-no-change-holds-is-an-issue.md),
  [ADR-0091](docs/decisions/project-template/0091-the-landing-check-counts-the-approvers-approval-of-the-head-where-its-secret-cant-be-read.md),
  [NCodeGroup/project-template#781](https://github.com/NCodeGroup/project-template/issues/781),
  [NCodeGroup/project-template#784](https://github.com/NCodeGroup/project-template/issues/784),
  [NCodeGroup/project-template#785](https://github.com/NCodeGroup/project-template/issues/785),
  [NCodeGroup/project-template#790](https://github.com/NCodeGroup/project-template/issues/790),
  [NCodeGroup/project-template#791](https://github.com/NCodeGroup/project-template/issues/791),
  [NCodeGroup/project-template#797](https://github.com/NCodeGroup/project-template/issues/797),
  [NCodeGroup/project-template#801](https://github.com/NCodeGroup/project-template/issues/801),
  [NCodeGroup/project-template#804](https://github.com/NCodeGroup/project-template/issues/804),
  [NCodeGroup/project-template#806](https://github.com/NCodeGroup/project-template/issues/806)).
- The project follows project-template v0.175.0: every command and prompt except `execute-step`, and the planner,
  reviewer and orchestrator agents, end by filing what their run taught as issues, problems with the template's
  shipped text in the repository the Landing section's new `template-feedback` line names and lessons about this
  project where `follow-ups` says; a plan's follow-up whose files are in another repository is filed there;
  `/run-epic` skips a story another session has already planned; a template update records each template version it
  takes as a decision; `AGENTS.md` names PowerShell 7.6 or later; and the update names a package's `Description` or
  `PackageTags` only when the build has lost it
  ([ADR-0092](docs/decisions/project-template/0092-every-command-files-the-problems-and-lessons-of-its-run-as-issues.md),
  [ADR-0093](docs/decisions/project-template/0093-a-follow-up-is-filed-in-the-repository-whose-files-it-changes.md),
  [ADR-0158](docs/decisions/project-template/0158-package-metadata-drift-names-only-lost-metadata.md),
  [NCodeGroup/project-template#808](https://github.com/NCodeGroup/project-template/issues/808),
  [NCodeGroup/project-template#809](https://github.com/NCodeGroup/project-template/issues/809),
  [NCodeGroup/project-template#811](https://github.com/NCodeGroup/project-template/issues/811),
  [NCodeGroup/project-template#812](https://github.com/NCodeGroup/project-template/issues/812),
  [NCodeGroup/project-template#813](https://github.com/NCodeGroup/project-template/issues/813),
  [NCodeGroup/project-template#816](https://github.com/NCodeGroup/project-template/issues/816)).
- The documentation site is built with NCodeGroup/docs v0.19.0, taken the day it was released, whose toolchain
  installs with pnpm; `CONTRIBUTING.md` names `--browser` for the layout check's browser
  ([#170](https://github.com/NCodeGroup/Buffers/issues/170),
  [ADR-1024](docs/decisions/1024-ncodegroup-docs-releases-are-taken-without-a-cooldown-during-the-build-out.md)).
- The project follows project-template v0.181.0: `./build/dod.ps1`, which `./build/gate.ps1` runs, checks the
  Markdown links in a Markdown stage when Node.js is on `PATH`, as CI's Markdown checks job does; `CONTRIBUTING.md`
  names PowerShell 7.6 or later where it named PowerShell 7; `build/Update-PublicApi.ps1` lists each RS0017 symbol
  only under the project whose build reported it; `docs/api-compatibility.md` says an extension-block member takes
  its member line and its static form; a template update writes its changelog entry right before its gate; a plan
  step that changes no file says `- Files: none` and makes no commit; every `gh api` path that holds `{owner}` and
  `{repo}` is quoted; no merge is recommended until every check run on the pull request's head has completed and
  none failed; `/triage-issues` judges an issue whose change already landed done; a `/run-issues-all-in` filter run
  takes the maintainer's word as authorizing protected paths; and `/plan-feature`, `/plan-issue` and
  `/decompose-issue` name the stack a web frontend uses
  ([ADR-0094](docs/decisions/project-template/0094-a-maintainers-word-in-the-session-authorizes-protected-paths-in-a-filter-run.md),
  [ADR-0095](docs/decisions/project-template/0095-a-web-frontend-uses-typescript-react-and-mui-and-a-documentation-site-uses-starlight.md),
  [NCodeGroup/project-template#818](https://github.com/NCodeGroup/project-template/issues/818),
  [NCodeGroup/project-template#819](https://github.com/NCodeGroup/project-template/issues/819),
  [NCodeGroup/project-template#821](https://github.com/NCodeGroup/project-template/issues/821),
  [NCodeGroup/project-template#822](https://github.com/NCodeGroup/project-template/issues/822),
  [NCodeGroup/project-template#825](https://github.com/NCodeGroup/project-template/issues/825),
  [NCodeGroup/project-template#834](https://github.com/NCodeGroup/project-template/issues/834),
  [NCodeGroup/project-template#837](https://github.com/NCodeGroup/project-template/issues/837),
  [NCodeGroup/project-template#838](https://github.com/NCodeGroup/project-template/issues/838),
  [NCodeGroup/project-template#840](https://github.com/NCodeGroup/project-template/issues/840),
  [NCodeGroup/project-template#841](https://github.com/NCodeGroup/project-template/issues/841),
  [NCodeGroup/project-template#846](https://github.com/NCodeGroup/project-template/issues/846),
  [NCodeGroup/project-template#847](https://github.com/NCodeGroup/project-template/issues/847),
  [NCodeGroup/project-template#862](https://github.com/NCodeGroup/project-template/issues/862)).
- The documentation site is laid out on the library master page of NCodeGroup/docs v0.23.0, taken the day it was
  released: the toolchain draws the landing page's hero, its badges, its list of situations and the API map, the
  landing page holds its sections in the toolchain's order, and the quick start shows the usual code before its
  example ([#173](https://github.com/NCodeGroup/Buffers/issues/173)).
- The project follows project-template v0.191.0: planning and re-planning run on Opus and every other stage on
  Sonnet, as `AGENTS.md` says; a run that opens or waits on a pull request watches it and fixes what blocks it, and
  `/run-issues` and `/run-epic` take `parallel:<n>`; `dotnet pack`, and with it `./build/gate.ps1` and CI, fails with
  `PT0205` on a packable project whose description is empty or the SDK's default; `.github/workflows/raise-baseline.yml`
  writes a new major version's suppressions again through `./build/Update-Baseline.ps1 -RegenerateSuppressions` and
  closes the issue and deletes the branch of each earlier raise; `build/Update-PublicApi.ps1` keeps the
  `PublicAPI.Unshipped.txt` lines `dotnet format` drops; the state script prints `unshipped-api` and `releasing`; a
  follow-up only a person can do is filed with the `needs-person` label; `AGENTS.md` says a plan writes its changelog
  entries to a file in `changelog.d/`; `CONTRIBUTING.md` names the PowerShell 7.6 floor once; and the decision
  records' Writing Rules name a pinned version by the file that pins it
  ([ADR-0096](docs/decisions/project-template/0096-a-regenerated-copy-counts-as-its-source-and-a-filter-run-stops-on-its-own-protected-paths.md),
  [ADR-0097](docs/decisions/project-template/0097-planning-runs-on-opus-and-every-other-stage-on-sonnet.md),
  [ADR-0098](docs/decisions/project-template/0098-runs-watch-their-pull-requests-fix-what-blocks-them-and-run-independent-work-side-by-side.md),
  [ADR-0099](docs/decisions/project-template/0099-epic-workers-reach-their-storys-repositories-and-person-only-work-stays-off-the-epic.md),
  [ADR-0204](docs/decisions/project-template/0204-a-package-that-publishes-the-sdks-default-description-is-named.md),
  [ADR-0205](docs/decisions/project-template/0205-a-package-without-a-description-of-its-own-fails-its-pack.md),
  [NCodeGroup/project-template#850](https://github.com/NCodeGroup/project-template/issues/850),
  [NCodeGroup/project-template#891](https://github.com/NCodeGroup/project-template/issues/891),
  [NCodeGroup/project-template#897](https://github.com/NCodeGroup/project-template/issues/897),
  [NCodeGroup/project-template#907](https://github.com/NCodeGroup/project-template/issues/907),
  [NCodeGroup/project-template#914](https://github.com/NCodeGroup/project-template/issues/914),
  [NCodeGroup/project-template#916](https://github.com/NCodeGroup/project-template/issues/916),
  [NCodeGroup/project-template#925](https://github.com/NCodeGroup/project-template/issues/925),
  [NCodeGroup/project-template#926](https://github.com/NCodeGroup/project-template/issues/926),
  [NCodeGroup/project-template#927](https://github.com/NCodeGroup/project-template/issues/927),
  [NCodeGroup/project-template#943](https://github.com/NCodeGroup/project-template/issues/943),
  [NCodeGroup/project-template#961](https://github.com/NCodeGroup/project-template/issues/961)).
- The documentation site's components draw each part flat, a hairline edge on a face with no shadow, and the
  picker's chosen answer takes the brand's wash and its edge, so the site no longer reads the tokens NCode Brand
  retired and builds with the toolchain once it vendors a newer brand
  ([#178](https://github.com/NCodeGroup/Buffers/issues/178)).
- The project follows project-template v0.203.0: a plan records an open issue it completes in a `Completes #<n>`
  decision and lists work only a CI run can do under `## After the first CI run`; `/run-issues` and `/run-feedback`
  re-run every failed check once before judging it, post a round's `/review` after its replies and keep the
  `Release:` and `Re-planned steps:` lines of the pull request description; a `protected:yes` word authorizes
  protected paths from the start; `.template/Test-MergeGate.ps1` counts a merge queue that merges one pull request
  at a time in place of the up-to-date requirement, and `.template/find-merge-hotspots.mjs` lists the files merges
  change and conflict in most; and `.github/workflows/code-review.yml` runs NCode Review v1.8.0
  ([ADR-0900](docs/decisions/project-template/0900-the-templates-every-project-records-continue-from-0900.md),
  [ADR-0901](docs/decisions/project-template/0901-a-protected-yes-word-in-the-request-authorizes-protected-paths-from-the-start.md),
  [ADR-0902](docs/decisions/project-template/0902-the-shipped-commands-improve-through-measured-changes-to-their-text.md),
  [ADR-0903](docs/decisions/project-template/0903-a-repositorys-answers-record-every-setting-the-baseline-takes-for-it.md),
  [ADR-0904](docs/decisions/project-template/0904-a-public-repository-merges-through-a-merge-queue-and-a-high-churn-file-takes-the-paved-path.md),
  [NCodeGroup/project-template#995](https://github.com/NCodeGroup/project-template/issues/995),
  [NCodeGroup/project-template#1015](https://github.com/NCodeGroup/project-template/issues/1015),
  [NCodeGroup/project-template#1017](https://github.com/NCodeGroup/project-template/issues/1017),
  [NCodeGroup/project-template#1051](https://github.com/NCodeGroup/project-template/issues/1051),
  [NCodeGroup/project-template#1056](https://github.com/NCodeGroup/project-template/issues/1056),
  [NCodeGroup/project-template#1081](https://github.com/NCodeGroup/project-template/issues/1081),
  [NCodeGroup/project-template#1088](https://github.com/NCodeGroup/project-template/issues/1088)).
- The project follows project-template v0.205.0: `/address-feedback` answers a review bot's finding that only asks a
  question `Autopilot: not changed` and keeps its rules under `merge: auto`; the planning commands bring a plan
  branch up to the default branch before they read code and before they write `PLAN.md`; `/plan-issue` stops on an
  issue whose work has landed; `/plan-bugfix` plans a list of review items; `/ship-plan` waits for a release workflow
  run still going on the merge commit before it tags or publishes; `/run-issues` waits for NCode Review's review of
  the head before it appends a step; a Copilot session whose subagent tool can't start the repository's custom agents
  runs each stage on a general-purpose subagent; `.template/check-markdown.mjs` skips a fenced block indented under a
  list item; and `.template/Test-MergeGate.ps1` reads a `required_checks` answer that names a check with a comma
  ([ADR-0905](docs/decisions/project-template/0905-the-evals-sign-in-to-claude-through-workload-identity-federation.md),
  [NCodeGroup/project-template#1077](https://github.com/NCodeGroup/project-template/issues/1077),
  [NCodeGroup/project-template#1091](https://github.com/NCodeGroup/project-template/issues/1091),
  [NCodeGroup/project-template#1094](https://github.com/NCodeGroup/project-template/issues/1094),
  [NCodeGroup/project-template#1105](https://github.com/NCodeGroup/project-template/issues/1105),
  [NCodeGroup/project-template#1110](https://github.com/NCodeGroup/project-template/issues/1110),
  [NCodeGroup/project-template#1125](https://github.com/NCodeGroup/project-template/issues/1125),
  [NCodeGroup/project-template#1128](https://github.com/NCodeGroup/project-template/issues/1128),
  [NCodeGroup/project-template#1136](https://github.com/NCodeGroup/project-template/issues/1136),
  [NCodeGroup/project-template#1143](https://github.com/NCodeGroup/project-template/issues/1143)).
- Package validation compares each package with the published 5.7.1 package.
- `AGENTS.md` says how a session whose shell has no `node` gets the Node.js release the documentation site's
  toolchain names, through nvs ([#180](https://github.com/NCodeGroup/Buffers/issues/180)).
- `AGENTS.md`, `docs/api-compatibility.md` and the documentation site's release pipeline describe
  `raise-baseline.yml` as it runs: it pushes `baseline-<version>` and opens an issue whose link opens the pull
  request that raises the package validation baseline, and closes the issue and deletes the branch of each earlier
  raise ([#177](https://github.com/NCodeGroup/Buffers/issues/177)).
- The documentation site is built with NCodeGroup/docs v0.26.0: the navigation and the "On this page" index are
  rails at the window's edges with the text column between them, the landing page's headline is the page's title,
  and the layout check publishes the site only once every page passes
  ([ADR-1024](docs/decisions/1024-ncodegroup-docs-releases-are-taken-without-a-cooldown-during-the-build-out.md)).
- Every sidebar label of the documentation site fits on one line, and the concept pages set their run-in labels in
  italic, as the toolchain's guidance for calm reading says.
- The documentation site's code blocks wrap their long lines instead of scrolling sideways.
- The documentation site's landing page leads to every guide from "Find your situation", and "Start here" leads to
  "Which buffer?".
- The documentation site's "Related" cards stand in one row, or two by two, and name each page by its title; its
  guides link the guides that cover what they mention, and a few sentences of its concept pages read more clearly.
- The documentation site's review checklist gives text to search a diff for from every guide
  ([#190](https://github.com/NCodeGroup/Buffers/issues/190)).
- The documentation site names `SecureMemoryPool<T>.Shared` and `MemoryPool<T>.Shared` in full wherever it means one
  of them ([#189](https://github.com/NCodeGroup/Buffers/issues/189)).
- Every guide on the documentation site lists its pitfalls the same way, in one list
  ([#187](https://github.com/NCodeGroup/Buffers/issues/187)).
- The project follows project-template v0.208.0: each Copilot skill longer than one read keeps its steps and
  sections in parts in its own `references/` folder, which its `SKILL.md` lists with the case each part is read in,
  while Claude Code's commands and VS Code's prompt files stay whole; `/plan-fable` and `/replan-fable`, Claude
  Code commands a person starts, plan and re-plan on the Fable model; `.template/Get-PlanState.ps1` prints
  `protected-paths`, and `/ship-plan` takes the extra instruction `answered`, which `/run-issues`,
  `/run-issues-all-in`, `/run-feedback` and `/run-epic` give it; `/replan-step` reads `PLAN.md` itself, and it and
  `/review-plan-diff` try a step that gives its code in a clone first; `/plan-issue` acts only on the comments of
  the run's own login or of an owner, member or collaborator; `/run-issues` and `/address-feedback` judge a finding
  about a command's behavior by running the command on a fixture; and a .NET project's Best Practices map answers
  `dynamic_analysis_unsafe` by checking for `unsafe` code
  ([ADR-0906](docs/decisions/project-template/0906-a-shipped-skill-longer-than-one-read-is-split-into-parts-in-its-own-folder.md),
  [ADR-0907](docs/decisions/project-template/0907-a-split-skills-files-keep-within-a-read-limit-and-a-split-proves-its-text-unchanged.md),
  [ADR-0908](docs/decisions/project-template/0908-a-person-starts-plan-fable-and-replan-fable-to-plan-on-fable.md),
  [NCodeGroup/project-template#1144](https://github.com/NCodeGroup/project-template/issues/1144),
  [NCodeGroup/project-template#1153](https://github.com/NCodeGroup/project-template/issues/1153),
  [NCodeGroup/project-template#1156](https://github.com/NCodeGroup/project-template/issues/1156),
  [NCodeGroup/project-template#1158](https://github.com/NCodeGroup/project-template/issues/1158),
  [NCodeGroup/project-template#1159](https://github.com/NCodeGroup/project-template/issues/1159),
  [NCodeGroup/project-template#1160](https://github.com/NCodeGroup/project-template/issues/1160),
  [NCodeGroup/project-template#1168](https://github.com/NCodeGroup/project-template/issues/1168),
  [NCodeGroup/project-template#1192](https://github.com/NCodeGroup/project-template/issues/1192)).

### Removed

- `build/site.ps1`: `node build/site.mjs`, the toolchain's launcher copied byte for byte, builds, checks and serves
  the documentation site locally ([#173](https://github.com/NCodeGroup/Buffers/issues/173),
  [ADR-1036](docs/decisions/1036-the-documentation-sites-launcher-is-the-toolchains-site-mjs-copied-byte-for-byte.md)).

## [5.7.1] - 2026-12-04

### Changed

- The project follows project-template v0.166.0: `.template/Publish-Release.ps1 -Notes <version> -OutFile <file>`
  writes a version's release notes from `CHANGELOG.md` and `changelog.d/` and tags and publishes nothing, and
  `changelog.d/README.md` says that a workflow or script of the project's own that publishes a release reads its
  notes that way; under `release: none`, `-Fold` also writes each entry file no release published into
  `## [Unreleased]`; and the comments above the step that reads whether the repository is public, in
  `scorecard.yml`, `dependency-review.yml` and `tag-release.yml`, say where a project lists its own copies of that
  step
  ([ADR-0087](docs/decisions/project-template/0087-notes-come-from-publish-release-and-release-none-folds-every-entry-file.md),
  [NCodeGroup/project-template#771](https://github.com/NCodeGroup/project-template/issues/771),
  [NCodeGroup/project-template#772](https://github.com/NCodeGroup/project-template/issues/772),
  [NCodeGroup/project-template#773](https://github.com/NCodeGroup/project-template/issues/773),
  [NCodeGroup/project-template#774](https://github.com/NCodeGroup/project-template/issues/774)).
- The project follows project-template v0.167.1: `/run-epic` asks once, before its first action, whether to run one
  pass or run on autopilot, `mode:pass` or `mode:autopilot` in the request answers it up front, and a Claude Code
  cloud session's hourly check-in runs one pass with `mode:pass`; and a pull request that a renumber or merge step
  merged the default branch into lands with a merge commit, else a squash, never by rebasing
  ([ADR-0088](docs/decisions/project-template/0088-the-epic-runner-asks-once-whether-to-run-one-pass-or-run-on-autopilot.md),
  [ADR-0089](docs/decisions/project-template/0089-a-pull-request-holding-a-merge-of-the-default-branch-never-lands-by-rebasing.md),
  [NCodeGroup/project-template#776](https://github.com/NCodeGroup/project-template/issues/776),
  [NCodeGroup/project-template#778](https://github.com/NCodeGroup/project-template/issues/778)).
- The package readme and the XML documentation of `BinaryTextFormat.HexUpper` and `BinaryTextFormat.HexLower` say that both hexadecimal formats decode digits in either case and differ only in the case they encode ([#163](https://github.com/NCodeGroup/Buffers/issues/163)).

## [5.7.0] - 2026-12-03

### Added

- `BinaryTextEncoding` validates text with `IsValid` and `IsValidUtf8`, sizes buffers with `GetEncodedLength`,
  `GetMaxDecodedLength` and `GetDecodedLength`, encodes into and decodes from a caller's span with `TryEncode`,
  `TryDecode`, `TryEncodeUtf8` and `TryDecodeUtf8`, writes UTF-8 text to a caller's writer of any type with
  `WriteEncodedUtf8` and `WriteDecodedUtf8`, and turns a public value into a `string` or a `byte[]` with
  `EncodeToString` and `DecodeToArray`, in every `BinaryTextFormat` with `Base64UrlStrict`'s checks; a `Try…` method
  returns `false` only for a short destination, and invalid text throws `FormatException` with the destination zeroed
  ([#144](https://github.com/NCodeGroup/Buffers/issues/144),
  [ADR-1035](docs/decisions/1035-binary-text-helpers-cover-spans-utf-8-validation-sizing-and-public-strings-and-arrays.md)).

### Changed

- Package validation compares each package with the published 5.6.1 package.
- `code-review.yml` keeps its NCode Review v1.7.0 pin without the cooldown exception ADR-0009 needed while that version was under three days old ([#138](https://github.com/NCodeGroup/Buffers/issues/138), [ADR-0009](docs/decisions/project-template/0009-new-dependency-versions-wait-a-cooldown.md)).
- The project follows project-template v0.158.0: the template's `tools/Set-RepositoryBaseline.ps1 -Repo NCodeGroup/Buffers` derives the repository's required checks from its `.copier-answers.yml`, `AGENTS.md` Landing section and default-branch workflows, `.template/Update-Project.ps1` prints that command after each update and keeps Copier's clone of the template in a folder of its own run, CI's `Markdown checks` job leaves out Markdown files under a `vendor/` folder, `raise-baseline.yml` raises the package validation baseline on the default branch as it is once nuget.org lists the version, CodeQL's analysis counts a JavaScript or TypeScript file only outside folders whose names start with a dot, `/run-feedback` and `/run-issues` recommend the merge of a pull request whose first review has no finding and open that recommendation with `Autopilot: ready to merge at <head commit>.`, `/ship-plan` and `/finish-plan` read a pull request merged after its branch was updated on GitHub as landed, `/run-epic` takes an epic from open to closed one pass at a time, in this repository or, as `<owner/repo>#<number>`, in another one across the repositories its Repositories callout names, and holds a story until its blocker's release is published, Stop the Line leaves Dependabot's update jobs out of the runs on the default branch's newest commit, `/plan-template-update` judges the open follow-up issues against the update so its pull request closes each one it completes and takes a project-owned hunk an earlier update deferred for such a follow-up, and `publish.yml` names the default branch when it refuses a release tag whose commit isn't on it ([ADR-0068](docs/decisions/project-template/0068-a-repositorys-answers-are-its-manifest-and-the-baseline-needs-only-its-name.md), [ADR-0069](docs/decisions/project-template/0069-a-dependabot-update-job-doesnt-stop-the-line.md), [ADR-0070](docs/decisions/project-template/0070-a-story-blocked-by-a-release-starts-once-the-release-is-published.md), [NCodeGroup/project-template#657](https://github.com/NCodeGroup/project-template/issues/657), [NCodeGroup/project-template#658](https://github.com/NCodeGroup/project-template/issues/658), [NCodeGroup/project-template#671](https://github.com/NCodeGroup/project-template/issues/671), [NCodeGroup/project-template#687](https://github.com/NCodeGroup/project-template/issues/687), [NCodeGroup/project-template#688](https://github.com/NCodeGroup/project-template/issues/688), [NCodeGroup/project-template#694](https://github.com/NCodeGroup/project-template/issues/694), [NCodeGroup/project-template#698](https://github.com/NCodeGroup/project-template/issues/698), [NCodeGroup/project-template#701](https://github.com/NCodeGroup/project-template/issues/701), [NCodeGroup/project-template#702](https://github.com/NCodeGroup/project-template/issues/702), [NCodeGroup/project-template#707](https://github.com/NCodeGroup/project-template/pull/707)).
- Pull requests land through auto-merge: `AGENTS.md`'s Landing section says `merge: auto`, so `/run-issues`, `/run-issues-all-in` and `/run-feedback` mark a clean pull request ready and turn on auto-merge once the merge gate is complete, and the ruleset's required checks, NCode Review's approval and the merge queue decide the merge; it also says `planning: NCodeGroup/planning`, the organization's planning repository whose epics hold this repository's stories ([#145](https://github.com/NCodeGroup/Buffers/issues/145), [ADR-0064](docs/decisions/project-template/0064-the-merge-gate-keeps-defects-off-the-default-branch-and-is-held-to-that-all-the-time.md), [ADR-0065](docs/decisions/project-template/0065-under-merge-auto-an-agent-lands-a-clean-pull-request-through-auto-merge.md)).
- The project follows project-template v0.162.0: `publish.yml` publishes packages from a release tag whose commit
  the default branch or a protected release line holds, as `GOVERNANCE.md` and `docs/assurance-case.md` say;
  `tag-release.yml` also runs every hour to tag and publish a release whose push event GitHub dropped, and attaches
  release notes longer than GitHub's 125,000 characters as a file; a release's version carries no prerelease label;
  `code-review-auto-merge.yml` turns auto-merge on for an NCode Review pin only where the branch's rules require a
  status check; Stop the Line also stops for a push workflow that has no run on a merge commit two hours after it
  landed, as `AGENTS.md` says; a Claude Code cloud session's clone runs the repository's Git hooks; and the
  dependent issues the planning commands file start once their blocker's release is published
  ([ADR-0074](docs/decisions/project-template/0074-images-publish-from-protected-release-lines-and-only-where-releases-publish-and-their-check-caches-layers.md),
  [ADR-0075](docs/decisions/project-template/0075-a-releases-version-carries-no-prerelease-label.md),
  [ADR-0080](docs/decisions/project-template/0080-a-push-workflow-that-doesnt-run-on-a-merge-commit-stops-the-line.md),
  [NCodeGroup/project-template#710](https://github.com/NCodeGroup/project-template/issues/710),
  [NCodeGroup/project-template#722](https://github.com/NCodeGroup/project-template/issues/722),
  [NCodeGroup/project-template#728](https://github.com/NCodeGroup/project-template/issues/728),
  [NCodeGroup/project-template#731](https://github.com/NCodeGroup/project-template/issues/731),
  [NCodeGroup/project-template#739](https://github.com/NCodeGroup/project-template/issues/739)).
- The project follows project-template v0.165.0: each plan writes its changelog entries to a file of its own in
  `changelog.d/`, which the release its pull request's merge makes publishes as its notes, and
  `.template/Publish-Release.ps1 -Fold` writes each published release's entries into `CHANGELOG.md`; the state script
  names a plan's decision record whose number another merged record took; `/run-issues`, `/run-issues-all-in`,
  `/run-feedback` and `/run-epic` count the NCode Review Approver's approval under `merge: auto`; `tag-release.yml`
  fails naming the exit code when its lookup of the commit to tag fails; ADR-0020 lists each job-level write the
  template's workflows grant; and `AGENTS.md` and `CONTRIBUTING.md` say the same
  ([ADR-0020](docs/decisions/project-template/0020-github-projects-are-scored-by-openssf-scorecard.md),
  [ADR-0036](docs/decisions/project-template/0036-a-required-approval-is-met-by-ncode-reviews-approver-app.md),
  [ADR-0080](docs/decisions/project-template/0080-a-push-workflow-that-doesnt-run-on-a-merge-commit-stops-the-line.md),
  [ADR-0081](docs/decisions/project-template/0081-changelog-entries-are-a-file-per-plan-and-the-merge-settles-the-version.md),
  [NCodeGroup/project-template#744](https://github.com/NCodeGroup/project-template/issues/744),
  [NCodeGroup/project-template#746](https://github.com/NCodeGroup/project-template/issues/746),
  [NCodeGroup/project-template#754](https://github.com/NCodeGroup/project-template/issues/754),
  [NCodeGroup/project-template#761](https://github.com/NCodeGroup/project-template/issues/761),
  [NCodeGroup/project-template#767](https://github.com/NCodeGroup/project-template/issues/767)).
- CodeQL runs in the merge queue again and skips its jobs there, as the template's workflow does, so a ruleset that
  requires a CodeQL check still gets one while the `push` run analyzes the merge commit
  ([ADR-0084](docs/decisions/project-template/0084-a-merge-queues-codeql-run-analyzes-nothing.md),
  [NCodeGroup/project-template#764](https://github.com/NCodeGroup/project-template/issues/764)).
- Invalid `Base64Url` text throws `FormatException` with the message "The text is not valid Base64url." from
  `RentDecoded` and `WriteDecoded` too ([#144](https://github.com/NCodeGroup/Buffers/issues/144),
  [ADR-1035](docs/decisions/1035-binary-text-helpers-cover-spans-utf-8-validation-sizing-and-public-strings-and-arrays.md)).
- Bytes too long to encode throw `ArgumentOutOfRangeException` for `bytes` from `RentEncoded` and `WriteEncoded` too,
  before anything is rented or written, in place of the `OverflowException` the `ReadOnlySequence<byte>` forms of
  `WriteEncoded` threw for a multi-segment sequence longer than `int.MaxValue` bytes
  ([#144](https://github.com/NCodeGroup/Buffers/issues/144),
  [ADR-1035](docs/decisions/1035-binary-text-helpers-cover-spans-utf-8-validation-sizing-and-public-strings-and-arrays.md)).
- The README, the documentation site's guide to turning a secret between text and bytes, and the API map show the new
  `BinaryTextEncoding` members ([#144](https://github.com/NCodeGroup/Buffers/issues/144)).

### Fixed

- CodeQL doesn't run in the merge queue, where its analysis outlived the queue's ref and failed its upload on the
  merge commit; the code-scanning rule doesn't apply to a merge queue group, and the `push` run analyzes the merge
  commit ([NCodeGroup/project-template#764](https://github.com/NCodeGroup/project-template/issues/764)).

## [5.6.1] - 2026-11-30

### Changed

- Package validation compares each package with the published 5.6.0 package.
- The package readme opens with the template's package header block, the package id and the CI, target framework, documentation and license badges, which nuget.org renders, and `README.md`'s `## Project` list opens with the template's list block ([ADR-0061](docs/decisions/project-template/0061-a-librarys-package-readmes-and-project-list-are-template-owned-blocks.md)).
- The project follows project-template v0.153.0: CI fails a gap in the READMEs' template blocks, checks every relative link in the repository's Markdown files in a `Markdown checks` job, and fails a pull request that adds a dependency with a known vulnerability (`dependency-review.yml`); `merge-gate.yml` checks the merge gate, `AGENTS.md`'s Landing section names the `merge` key, set to `person`, and a dev container (`.devcontainer/`) sets up a GitHub Codespace with the project's tools; packages publish from the `nuget` environment, which takes release tags only, with no approval after the merge, as `GOVERNANCE.md`, `SECURITY.md`, `CONTRIBUTING.md` and the documentation site say ([ADR-0062](docs/decisions/project-template/0062-a-projects-dev-container-is-set-up-as-copilots-runner-is.md), [ADR-0063](docs/decisions/project-template/0063-the-default-branch-is-always-deployable-and-the-merge-gate-is-the-only-gate.md), [ADR-0064](docs/decisions/project-template/0064-the-merge-gate-keeps-defects-off-the-default-branch-and-is-held-to-that-all-the-time.md), [ADR-0065](docs/decisions/project-template/0065-under-merge-auto-an-agent-lands-a-clean-pull-request-through-auto-merge.md), [ADR-0135](docs/decisions/project-template/0135-packages-are-published-from-a-github-release-through-trusted-publishing.md)).

## [5.6.0] - 2026-11-29

### Added

- `BinaryTextEncoding.WriteEncoded` and `WriteDecoded` write encoded text or decoded bytes in every `BinaryTextFormat`, from a span or a `ReadOnlySequence<T>`, to a caller's `IBufferWriter<T>`, such as a writer from `BufferFactory` or a `PipeWriter`, or to a writer of any type passed by `ref`, such as a `FixedSpanBufferWriter<T>` or a `stackalloc` span through `GetFixedBufferWriter()`, and return the number of elements written; a multi-segment sequence is joined once in a rented buffer, zeroed when `isSensitive` is true, and invalid text throws `FormatException` with the writer not advanced and the span it handed out zeroed ([#140](https://github.com/NCodeGroup/Buffers/issues/140), [ADR-1033](docs/decisions/1033-binary-text-helpers-write-to-a-callers-buffer-writer.md), [ADR-1034](docs/decisions/1034-the-public-api-takes-every-kind-of-memory-destination-ref-structs-included.md)).

### Changed

- Package validation compares each package with the published 5.5.0 package.
- The documentation site is built with NCodeGroup/docs v0.18.0, taken the day it was released, with NCode Brand 0.13.0: a page's content column is up to 52rem wide, the sidebar, the page and the "On this page" panel stay together in the middle of a wide window, and inline code sits on the brand's code tint; every page passes its layout check ([ADR-1024](docs/decisions/1024-ncodegroup-docs-releases-are-taken-without-a-cooldown-during-the-build-out.md)).
- The project follows project-template v0.145.0: `scorecard.yml` pins `ossf/scorecard-action` v2.6.0, which runs Scorecard v5.7.0, `AGENTS.md`, `CONTRIBUTING.md` and `GOVERNANCE.md` say that where NCode Review's approver is set up, its approval meets the ruleset's required approval, Claude Code runs every Bash and PowerShell command without asking while its Read tool still can't read `.env` files or the root `secrets/` folder, and `raise-baseline.yml`, `release-provenance.yml` and the template's scripts take a version only in ASCII digits; `code-review.yml` pins NCode Review v1.7.0, which reviews a pull request from a fork once it is ready and never approves it, and reviews and approves Dependabot's own pull requests; CodeQL runs through `.github/workflows/codeql.yml`, which analyzes every pull request, a fork's too, instead of GitHub's default setup; and CI checks that the SDK and the target framework are LTS releases Microsoft supports, and warns where `README.md` doesn't open with the header the template renders from `.copier-answers.yml` or doesn't follow the library layout ([ADR-0020](docs/decisions/project-template/0020-github-projects-are-scored-by-openssf-scorecard.md), [ADR-0036](docs/decisions/project-template/0036-a-required-approval-is-met-by-ncode-reviews-approver-app.md), [ADR-0041](docs/decisions/project-template/0041-ncode-review-reviews-and-approves-dependabots-pull-requests.md), [ADR-0043](docs/decisions/project-template/0043-ncode-review-reviews-a-forks-ready-pull-request-and-never-approves-it.md), [ADR-0044](docs/decisions/project-template/0044-a-fork-pull-request-merges-without-a-bypass.md), [ADR-0055](docs/decisions/project-template/0055-a-librarys-readme-header-is-a-template-owned-block.md), [ADR-0155](docs/decisions/project-template/0155-dotnet-code-targets-only-lts-releases-and-prose-names-no-dotnet-version.md), [NCodeGroup/project-template#491](https://github.com/NCodeGroup/project-template/pull/491), [NCodeGroup/project-template#492](https://github.com/NCodeGroup/project-template/issues/492)).
- The contribution policy is `curated`: issues and discussion are welcome, and code is by invitation while the design settles, as `README.md` and `CONTRIBUTING.md` say; `docs/replies.md` holds the replies the maintainers post to people outside the project ([#136](https://github.com/NCodeGroup/Buffers/issues/136), [ADR-0052](docs/decisions/project-template/0052-each-repository-states-its-contribution-policy-and-the-baseline-enforces-it.md), [ADR-0058](docs/decisions/project-template/0058-a-projects-contribution-policy-is-cited-from-its-readme.md)).
- `Secret.Create<T, TState>` takes a ref struct state, such as a `ReadOnlySpan<T>`, and `PooledTextBuilder.Append<T>` formats a ref struct value ([ADR-1034](docs/decisions/1034-the-public-api-takes-every-kind-of-memory-destination-ref-structs-included.md)).
- The README, the documentation site's guide to turning a secret between text and bytes, and the API map show `WriteEncoded` and `WriteDecoded` ([#140](https://github.com/NCodeGroup/Buffers/issues/140)).

### Fixed

- The publishing workflow grants its baseline job `contents: write` and `issues: write`, the permissions `raise-baseline.yml` declares, so its run starts and the release's packages reach nuget.org ([NCodeGroup/project-template#467](https://github.com/NCodeGroup/project-template/pull/467)).
- The publishing workflow accepts a release tag only when the whole tag is a lowercase `v` and a version in ASCII digits, such as `v1.2.3` or `v1.2.3-rc.1`, so a tag with other Unicode digits, a final line break or a capital `V` publishes nothing ([NCodeGroup/project-template#492](https://github.com/NCodeGroup/project-template/issues/492)).

## [5.5.0] - 2026-11-21

### Changed

- Package validation compares each package with the published 5.4.0 package.
- The project follows project-template v0.111.0: the build's `Copyright` carries no year taken from the build machine's clock, so a rebuild of a release's tag produces the same packages, `ci.yml` builds the packages twice and compares them in a `reproducible-build` job, `code-review.yml` pins NCode Review v1.5.0 and passes the approver key, and `raise-baseline.yml` pushes `baseline-<version>` and opens an issue whose link opens the pull request ([ADR-0154](docs/decisions/project-template/0154-a-library-build-takes-nothing-from-the-clock-and-ci-builds-it-twice.md), [ADR-0036](docs/decisions/project-template/0036-a-required-approval-is-met-by-ncode-reviews-approver-app.md)).

## [5.4.0] - 2026-11-20

### Added

- `BinaryTextFormat.Base64UrlStrict` decodes only the canonical unpadded Base64url JOSE requires (RFC 7515 section 2): `BinaryTextEncoding.RentDecoded` throws `FormatException` for `=` padding, whitespace, a character outside the URL-safe alphabet or a final character with unused bits set, and `RentEncoded` writes the same text as `Base64Url` ([#123](https://github.com/NCodeGroup/Buffers/issues/123), [ADR-1031](docs/decisions/1031-a-strict-base64url-format-decodes-only-the-canonical-unpadded-text-jose-requires.md)).

### Changed

- The project follows project-template v0.108.0: `/run-issues-all-in` runs a whole set of issues as one plan and one draft pull request, `/best-practices` reports OpenSSF Scorecard results and answers for the default branch, and `build/Update-Baseline.ps1` removes baseline suppressions when it raises the baseline to a new major version ([ADR-0032](docs/decisions/project-template/0032-a-plan-is-released-only-when-it-changes-what-a-release-ships.md), [ADR-0033](docs/decisions/project-template/0033-an-all-in-run-lifts-the-autopilots-limits-on-the-maintainers-word.md), [ADR-0037](docs/decisions/project-template/0037-best-practices-reports-scorecard-and-answers-for-the-default-branch.md)).
- Package validation compares each package with the published 5.3.2 package.
- The documentation of `BinaryTextFormat.Base64Url` says that decoding also accepts `=` padding and whitespace, and the README and the documentation site's guides to turning a secret between text and bytes and to reading a secret without a string name `Base64UrlStrict` ([#123](https://github.com/NCodeGroup/Buffers/issues/123)).

## [5.3.2] - 2026-11-19

### Added

- `build/site.ps1` builds, layout-checks and serves the documentation site with the NCodeGroup/docs toolchain cloned beside the main checkout, from the main checkout and from a plan's worktree alike, and runs the toolchain with `node`, so no option passes through npm; `AGENTS.md` and `CONTRIBUTING.md` give its commands ([#116](https://github.com/NCodeGroup/Buffers/issues/116)).

### Changed

- Package validation compares each package with the published 5.3.1 package.
- The documentation site's "Ways to get it wrong" page gives each pitfall what you write, what happens, why and what to write instead a line each, as the guides do, and lists its compiler errors as the guides list their pitfalls ([#115](https://github.com/NCodeGroup/Buffers/issues/115)).

## [5.3.1] - 2026-11-19

### Changed

- Package validation compares each package with the published 5.3.0 package.
- The documentation site reads more calmly: an evidence mark is its kind's glyph, which names the evidence on hover and to a screen reader and writes out only a ledger row or a record such as `ADR-1027`; pages open without the page-kind label, and guides without the "You'll use" line; each guide's pitfalls give what you write, what happens and what to write instead a line each; and the sidebar's guide groups start closed, with one-line labels.

## [5.3.0] - 2026-11-19

### Added

- `BufferFactory.RentRandom` rents a buffer of the length you ask for, filled from `RandomNumberGenerator`; `isSensitive` chooses the secure pool ([ADR-1027](docs/decisions/1027-text-base64-hex-and-random-helpers-rent-their-output-and-return-its-owner.md)).
- `RentBytes` and `RentChars`, extension methods on `Encoding`, encode text into a rented byte buffer and decode bytes into a rented char buffer of the exact length, so `SecureEncoding.UTF8.RentBytes(password, isSensitive: true, out Span<byte> bytes)` leaves no array behind ([ADR-1027](docs/decisions/1027-text-base64-hex-and-random-helpers-rent-their-output-and-return-its-owner.md)).
- `BinaryTextEncoding.RentDecoded` and `RentEncoded` decode Base64, Base64url and hexadecimal text, named by `BinaryTextFormat`, into a rented byte buffer, and encode bytes into a rented char buffer; invalid text throws `FormatException` after the rented buffer is returned, zeroed when `isSensitive` is true ([ADR-1027](docs/decisions/1027-text-base64-hex-and-random-helpers-rent-their-output-and-return-its-owner.md)).
- `GetSpanLease` on `ReadOnlySequence<T>`, such as a `PipeReader`'s buffer, reads it as one span, copying into a rented buffer only when it spans several segments.
- `BufferFactory.CreateContiguousBufferWriter` returns `ContiguousBufferWriter<T>`, a pooled `IBufferWriter<T>` whose data is one span; with `isSensitive: true` it zeroes each buffer it outgrows and its buffer on `Dispose` ([ADR-1028](docs/decisions/1028-growable-writers-streams-and-text-builders-zero-each-buffer-they-outgrow.md)).
- `BufferFactory.CreatePooledStream` returns `PooledMemoryStream`, a seekable read-write `Stream` over one pooled buffer that zeroes each buffer it outgrows, the bytes `SetLength` cuts off and its buffer on `Dispose`; its `Read`, `Write`, `CopyTo`, `ReadByte` and `WriteByte` copy through no temporary array that nothing zeroes ([ADR-1028](docs/decisions/1028-growable-writers-streams-and-text-builders-zero-each-buffer-they-outgrow.md)).
- `PooledTextBuilder`, a `ref struct` that builds text from strings, characters and formattable values in a pooled buffer, optionally starting in a `stackalloc` span, and zeroes each buffer it outgrows and its buffer on `Dispose` when `isSensitive` is true ([ADR-1028](docs/decisions/1028-growable-writers-streams-and-text-builders-zero-each-buffer-they-outgrow.md)).
- `Secret<T>` and `Secret.Create` hold a secret in a pinned, pooled buffer that `Dispose` zeroes; `ToString()` and the debugger show `[REDACTED]`, `Equals` compares the contents in fixed time, and `Reveal()` is the one way to read it ([ADR-1029](docs/decisions/1029-secret-t-holds-a-secret-it-never-prints.md)).
- `SecureMemoryPool<T>` reports rentals, returns and buffers dropped under memory pressure on the `NCode.Buffers` meter, `BufferMetrics.MeterName`; `docs/metrics.md` lists the instruments ([ADR-1030](docs/decisions/1030-the-secure-pool-reports-metrics-through-one-static-meter.md)).
- The documentation site has guides to turning a secret between text, Base64, hex and bytes, building a secret that grows in one piece, keeping a secret in a field, and watching the secure pool; "Which buffer?", the buffer behavior matrix and the API map cover the new types.

### Changed

- Package validation compares each package with the published 5.2.5 package.
- The documentation site is served at https://buffers.ncode.io/, and the READMEs and the package's project website link there; GitHub Pages redirects every page at https://ncodegroup.github.io/Buffers/ to it ([ADR-1026](docs/decisions/1026-the-documentation-site-is-served-at-buffers-ncode-io.md)).
- `Sequence<T>.GetSpanLease` throws `OverflowException` for data longer than `int.MaxValue`, as the `ReadOnlySequence<T>` overload does, where it threw `ArgumentOutOfRangeException` from a rental of a negative size.
- The roadmap's scope includes the rent-and-fill helpers, the growable buffers, the secret holder and the pool's metrics.
- The documentation site's design decisions, "How the buffers work" and "Objections and alternatives" pages describe the secure pool's meter, where they said the library records no metrics.
- The site's evidence links tests and source lines at a commit that holds 5.3.0's code.

## [5.2.5] - 2026-11-18

### Changed

- Package validation compares each package with the published 5.2.4 package.
- The project follows project-template v0.104.0: the package's project website, https://ncodegroup.github.io/Buffers/, comes from `site.url` in `docs/site/site.config.json` instead of a setting in the project file, so it follows the site if it moves ([ADR-0152](docs/decisions/project-template/0152-a-packages-project-page-is-its-documentation-site.md)).

## [5.2.4] - 2026-11-18

### Changed

- The documentation site is built with NCodeGroup/docs v0.15.0, taken the day it was released, whose build loads every page at 1440, 1280, 1024 and 390 pixels wide and fails an element that leaves the page's content column or hides part of its content sideways; every page passes it ([#105](https://github.com/NCodeGroup/Buffers/issues/105), [ADR-1024](docs/decisions/1024-ncodegroup-docs-releases-are-taken-without-a-cooldown-during-the-build-out.md)).
- An evidence link on the documentation site shows the whole name of the test, sample or source it opens, wrapping a long name, where it cut the name short with an ellipsis ([#105](https://github.com/NCodeGroup/Buffers/issues/105)).
- The objections page sets the six ways to hold a secret side by side as a card per way, each field labelled, where a table hid most of its columns behind a sideways scroll ([#105](https://github.com/NCodeGroup/Buffers/issues/105)).
- The quick start's output wraps its lines instead of scrolling sideways, and on a phone the review checklist and the ownership timeline fit the page's width ([#105](https://github.com/NCodeGroup/Buffers/issues/105)).
- The home page's hero takes its single column beside the sidebar from the documentation toolchain, and looks as it did ([#106](https://github.com/NCodeGroup/Buffers/issues/106)).

## [5.2.3] - 2026-11-18

### Changed

- Package validation compares each package with the published 5.2.2 package.
- The documentation site's home page shows the sidebar, as every other page does, so the navigation stays in place when you choose Overview, and on a phone the home page has the menu button.
- The site's API map and buffer behavior matrix draw each entry as a card, so every field shows at any window width, where they hid columns behind a sideways scroll.
- A card on the documentation site that holds an evidence link fits its column, so the home page and the quick start no longer scroll sideways beside the sidebar.
- The package's project website, the link nuget.org shows as "Project website", is the documentation site, https://ncodegroup.github.io/Buffers/; the source repository link opens GitHub.

## [5.2.2] - 2026-11-18

### Added

- The documentation site is published to GitHub Pages, at https://ncodegroup.github.io/Buffers/, from every push to `main`, and `README.md` and the package README link to it ([#99](https://github.com/NCodeGroup/Buffers/issues/99), [ADR-1025](docs/decisions/1025-the-documentation-site-is-published-to-github-pages-from-the-default-branch.md)).

### Changed

- Package validation compares each package with the published 5.2.1 package.
- The site's proof of fixed-time comparison (R4) cites the test that compares spans whose only difference is in the first chunk, the buffer behavior reference cites the test that rents from `SecureMemoryPool<T>.Shared` after disposing it, and the proof that a fixed buffer writer never writes past its memory (R6) covers `Advance`, with the tests of counts near `int.MaxValue` and both writers' `Advance` ([#93](https://github.com/NCodeGroup/Buffers/issues/93), [#94](https://github.com/NCodeGroup/Buffers/issues/94)).

### Fixed

- The site's links to tests and source lines open the lines they name, at a `main` commit that holds the 5.1.3 fixes, and its pages describe `FixedTimeEquals<T>` comparing in chunks of at most `int.MaxValue` bytes, where they said the library has no comparison loop of its own ([#93](https://github.com/NCodeGroup/Buffers/issues/93), [#94](https://github.com/NCodeGroup/Buffers/issues/94)).

## [5.2.1] - 2026-11-18

### Changed

- Package validation compares each package with the published 5.2.0 package.
- The documentation site is built with NCodeGroup/docs v0.13.0, taken the day it was released while the toolchain is built out, and its components read the brand's public tokens, with the values they had ([#81](https://github.com/NCodeGroup/Buffers/issues/81), [ADR-1024](docs/decisions/1024-ncodegroup-docs-releases-are-taken-without-a-cooldown-during-the-build-out.md)).
- The guide to ban the leaky APIs shows `BannedSymbols.Buffers.txt`, the start of `BannedSymbols.Encoding.txt`, the banned-symbols `ItemGroup` of `Directory.Build.props` and `BufferFactory`'s `RS0030` suppression as they are in the repository, each linked to its lines at the commit the site was built from, and links the lists at v5.2.0 ([#81](https://github.com/NCodeGroup/Buffers/issues/81)).
- The documentation site's build fails when a guide lacks a heading of its kind: The usual code, With NCode.Buffers, Pitfalls, What this does not fix and Checklist, in order, or Check your work for the two numbered procedures; `build/Update-ReviewChecklist.ps1` gathers the guides that rule covers and fails on one without its Checklist ([#82](https://github.com/NCodeGroup/Buffers/issues/82)).

## [5.2.0] - 2026-11-17

### Added

- Tests that a buffer `BufferFactory.Rent` returns into a `Span<T>` with `isSensitive: true` is all zeros after its owner is disposed, past the requested length too, and that a sensitive buffer larger than one page is all zeros after its owner is disposed; that every segment of a sensitive `CreatePooledBufferWriter` with two segments is all zeros after the writer is disposed; and that the copy `GetSpanLease` makes of a sensitive writer with two segments is all zeros after the lease is disposed, while the writer keeps its data. `SecureArrayLifetimeTests.Constructor_AllocatesPinnedArray` asserts that the array is on the Pinned Object Heap ([#87](https://github.com/NCodeGroup/Buffers/issues/87)).
- `./build/gate.ps1` runs `build/Test-XmlDocExamples.ps1`, which compiles every example in the XML documentation and fails on one that does not compile or whose `<code>` tag is not alone on its line ([#83](https://github.com/NCodeGroup/Buffers/issues/83)).

### Changed

- Package validation compares each package with the published 5.1.3 package.
- The package does not list JetBrains.Annotations as a dependency: the reference is build-time only, because none of its attributes reaches the assembly. A consumer that uses JetBrains.Annotations references it directly ([#88](https://github.com/NCodeGroup/Buffers/issues/88), [ADR-1022](docs/decisions/1022-jetbrains-annotations-is-a-build-time-reference-not-a-package-dependency.md)).

### Fixed

- The `SecureArrayLifetime<T>` constructor and `SecureArrayLifetime<T>.Create` throw `ArgumentOutOfRangeException` with `ParamName` `length` for a negative length, as `BufferFactory.CreatePinnedArray` does, instead of `OverflowException`; and `BufferFactory.Rent` checks a negative `minBufferSize` before it rents, throwing `ArgumentOutOfRangeException` with `ParamName` `minBufferSize`, where it rented a buffer first for -1 or reported the pool's parameter name ([#86](https://github.com/NCodeGroup/Buffers/issues/86), [ADR-1021](docs/decisions/1021-a-negative-length-or-size-throws-argumentoutofrangeexception-before-anything-is-allocated.md)).
- The XML documentation and the site's API reference describe what the code does: when `SecureMemoryPool<T>` drops its cache, what `Clear` on the fixed buffer writers leaves for `Reset`, that a lifetime's span still reaches the zeroed memory after `Dispose`, that every `Dispose` of a `RefSpanLease<T>` reaches its owner, and that `FixedTimeEquals<T>` does not hide the length; the `CreateArrayBufferWriter`, `RefSpanLease<T>` and `FixedTimeEquals<T>` examples compile ([#83](https://github.com/NCodeGroup/Buffers/issues/83)).
- `README.md`, `docs/architecture.md` and `docs/assurance-case.md` say which APIs take `isSensitive`, when the pool drops its cache, what a span reaches after its owner is disposed, what a second `Dispose` does, and that CodeQL runs through GitHub's code scanning default setup ([#84](https://github.com/NCodeGroup/Buffers/issues/84)).
- [ADR-1020](docs/decisions/1020-the-unmanaged-constraint-rests-on-byte-views-and-zeroing-not-on-pinned-allocation.md) amends ADR-1006 with the reasons the `unmanaged` constraint holds on the target framework, where a pinned allocation accepts any element type, and the site's design decisions page gives them ([#85](https://github.com/NCodeGroup/Buffers/issues/85)).

## [5.1.3] - 2026-11-17

### Added

- Thirteen pages of the documentation site: guides to reject malformed UTF-8 and ASCII, serialize into a buffer that must not grow, split delimited text without copying substrings, ban the leaky APIs at build time, test that your code zeroes its secrets, review a change that touches secrets, and give pipes and stream readers a pool that cleans up; concepts on how the buffers work and why the library is built this way; objections and alternatives, and the package's versions, support and verification; and references for buffer behavior, sizes and pooling, and every public member ([#68](https://github.com/NCodeGroup/Buffers/issues/68)).
- Decision records ADR-1011 to ADR-1018 for the design rules the code keeps: no finalizer, the 4096-byte page, allocation without clearing, `SecureSpanLifetime<T>` not pinning, the secure pool's cache and when it is dropped, zeroing and comparison through `CryptographicOperations`, Nerdbank.Streams' `Sequence<T>`, and neither locking nor encrypting memory ([#68](https://github.com/NCodeGroup/Buffers/issues/68)).

### Changed

- Package validation compares each package with the published 5.1.2 package.
- `./build/gate.ps1` runs `build/Test-AssertApiMap.ps1`; `build/Test-SiteEvidence.ps1` fails when the site's API map and `PublicAPI.Shipped.txt` differ; and `build/Update-ReviewChecklist.ps1 -Check` fails when the review checklist is out of step with the guides' Checklist sections ([#68](https://github.com/NCodeGroup/Buffers/issues/68)).

### Fixed

- `CryptographicOperations.ZeroMemory<T>` zeroes, and `CryptographicOperations.FixedTimeEquals<T>` compares, spans of more than `int.MaxValue` bytes, in chunks of at most that many bytes. Such a span threw `OverflowException` before any byte was zeroed or compared, so disposing a sensitive buffer, a `SecureArrayLifetime<T>` or a `SecureSpanLifetime<T>` of 2 GiB or more, of an element type wider than one byte, threw and left the buffer as it was ([#89](https://github.com/NCodeGroup/Buffers/issues/89)).
- `FixedSpanBufferWriter<T>.Advance` and `FixedMemoryBufferWriter<T>.Advance` throw `InvalidOperationException` and leave the writer as it was for every count larger than `FreeCapacity`. A count that took `WrittenCount + count` past `int.MaxValue` was accepted and made `WrittenCount` negative, after which `Reset()` threw `ArgumentOutOfRangeException` without zeroing what had been written ([#90](https://github.com/NCodeGroup/Buffers/issues/90)).
- `SecureMemoryPool<T>.Shared` ignores `Dispose`, as `MemoryPool<T>.Shared` does, so it stays usable and keeps its cache whoever disposes it. Disposing it made every later rental of that element type through `Shared` throw `ObjectDisposedException` for the rest of the process, and with it every sensitive rental the library makes: `BufferFactory.Rent` with `isSensitive: true`, a sensitive `CreatePooledBufferWriter` once it grows, and `GetSpanLease` and `ConsumeAsContiguousSpan` with `isSensitive: true` on a multi-segment sequence. A pool created with `new SecureMemoryPool<T>()` still drops its cache and makes `Rent` throw when disposed ([#91](https://github.com/NCodeGroup/Buffers/issues/91), [ADR-1023](docs/decisions/1023-the-shared-secure-pool-ignores-dispose.md)).

## [5.1.2] - 2026-11-17

### Fixed

- `FixedSpanBufferWriter<T>.Reset()` and `FixedMemoryBufferWriter<T>.Reset()` zero the written part with `CryptographicOperations.ZeroMemory`, which the runtime does not optimize away, instead of `Span<T>.Clear()`; an element type that is or contains a reference is still set to its default with `Span<T>.Clear()` ([#74](https://github.com/NCodeGroup/Buffers/issues/74)).

## [5.1.1] - 2026-11-17

### Changed

- Package validation compares each package with the published 5.1.0 package.

### Fixed

- A culture-aware `StringSegments.Split` or `SplitSegments` cuts out exactly the text the separator matched, whose length can differ from the separator's, such as the precomposed `é` matched by `e` and a combining acute accent: it no longer drops or keeps characters next to the match, or throws `ArgumentOutOfRangeException` when the match ends the value ([ADR-1019](docs/decisions/1019-a-string-separator-that-matches-no-text-leaves-the-value-whole.md)).

### Security

- A pooled sensitive buffer is zeroed and returned to the pool every time its owner is disposed. A buffer of 4096 bytes or less rented with `isSensitive: true`, through `BufferFactory.Rent`, `SecureMemoryPool<T>`, a sensitive `CreatePooledBufferWriter`, `GetSpanLease` or `ConsumeAsContiguousSpan`, was zeroed and returned only the first time: from its second rental on, `Dispose` left its contents in memory and dropped the buffer. Every rental gets an owner of its own, so a second `Dispose` of an earlier rental never touches a later one ([GHSA-7mw4-65fw-m3xr](https://github.com/NCodeGroup/Buffers/security/advisories/GHSA-7mw4-65fw-m3xr)).
- `StringSegments.Split` and the `SplitSegments` extensions with a `ReadOnlySpan<char>` separator return one segment holding the whole value when the separator matches no text, such as an empty separator, as `string.Split(string)` does, instead of looping until the process runs out of memory ([GHSA-pmgm-gmr9-6v3g](https://github.com/NCodeGroup/Buffers/security/advisories/GHSA-pmgm-gmr9-6v3g), [ADR-1019](docs/decisions/1019-a-string-separator-that-matches-no-text-leaves-the-value-whole.md)).

## [5.1.0] - 2026-11-16

### Added

- The content of a documentation site, in `docs/site/`, which the shared Astro Starlight toolchain in [NCodeGroup/docs](https://github.com/NCodeGroup/docs) builds, so this repository holds no npm manifest or lockfile. A workflow builds the site on every pull request, and nothing publishes it yet ([#56](https://github.com/NCodeGroup/Buffers/issues/56), [ADR-1009](docs/decisions/1009-the-documentation-site-is-narrative-guides-built-by-a-shared-toolchain-outside-this-repository.md)). The site holds:
  - A landing page: the usual code beside the same method written with NCode.Buffers, what the library does and does not do with the evidence for each, and a guide for each situation.
  - Start: a quick start that shows a key turn to zeros, a "Which buffer?" picker of at most four questions with a card for each of the ten buffers, and what the library protects and what it does not.
  - Six guides, each the usual code, what it leaves in memory, the fix, its pitfalls, what it does not fix and a checklist: derive a key from a password, verify a MAC without leaking timing, work with an API that takes or returns `byte[]`, build a secret of unknown length, read a secret without leaving a string behind, and keep a secret across an `await` or in a field.
  - Concepts: how secrets leak in managed code, with nine leak cards and a memory strip that steps through the life of a key, and who zeroes what, and when.
  - Evidence: each requirement the library accepts, with the tests that fail when it stops being true, the source lines behind it and what that evidence does not show.
  - Reference: the ways to get it wrong, by symptom, with the compiler errors and what to write instead.
- `tests/NCode.Buffers.Site.Tests`, a test project for the site's samples that cannot see the library's internal members; a page includes a sample by its key when the site is built ([ADR-1010](docs/decisions/1010-site-samples-are-compiled-tests-in-a-project-of-their-own-included-by-key-when-the-site-is-built.md)).
- Each release tag from 5.1.0 on is signed with gitsign through Sigstore's keyless signing, and `SECURITY.md`'s Verify a Release section shows how to check one with `gitsign verify-tag` ([#69](https://github.com/NCodeGroup/Buffers/issues/69), [ADR-0028](docs/decisions/project-template/0028-github-releases-are-immutable-and-their-tags-signed.md)).

### Changed

- Package validation compares every package with the published 5.0.3 package ([ADR-1001](docs/decisions/1001-each-package-is-validated-against-the-last-released-package.md)).
- `./build/gate.ps1` fails on a line that MarkdownSnippets or the site's build takes for a sample marker unless it is `// begin-snippet: <Key>` alone on its line, on a sample key that is not PascalCase letters and digits, on one defined twice, on a site sample's key that does not start with `Site`, on any other key that does, and when `dotnet mdsnippets` changes an `.mdx` file; `mdsnippets.json` keeps MarkdownSnippets off `.mdx` pages and `.astro` components ([ADR-1010](docs/decisions/1010-site-samples-are-compiled-tests-in-a-project-of-their-own-included-by-key-when-the-site-is-built.md)).
- `./build/gate.ps1` runs `build/Test-SiteEvidence.ps1`, which fails when a test, sample or source line the site cites is gone or has moved, and when a line a page marks on a sample does not match exactly one line of it.
- A release is tagged only once CI passes again on the commit its pull request merged ([#69](https://github.com/NCodeGroup/Buffers/issues/69), [ADR-0026](docs/decisions/project-template/0026-tests-gate-coverage-at-the-gold-thresholds-and-a-release-waits-for-them.md)).
- A pull request merges once NCode Review approves it, or a maintainer approves one a bot opened, and `CONTRIBUTING.md` lists the review requirements ([#69](https://github.com/NCodeGroup/Buffers/issues/69), [ADR-0022](docs/decisions/project-template/0022-ncode-reviews-approval-gates-the-merge.md)).
- `SECURITY.md` promises an acknowledgement of a vulnerability report within 14 days ([#69](https://github.com/NCodeGroup/Buffers/issues/69)).
- The workflow and script that raise the package validation baseline after each release are the project template's ([#69](https://github.com/NCodeGroup/Buffers/issues/69), [ADR-0150](docs/decisions/project-template/0150-a-workflow-raises-the-package-validation-baseline-after-each-release.md), [ADR-0151](docs/decisions/project-template/0151-release-follow-ups-are-jobs-publish-calls.md)).

## [5.0.3] - 2026-11-15

### Added

- After each stable release is published, `publish.yml` calls `.github/workflows/raise-baseline.yml`, which opens the draft pull request that raises the package validation baseline, and `build/Update-Baseline.ps1` does it by hand ([ADR-1007](docs/decisions/1007-a-workflow-raises-the-package-validation-baseline-after-each-release.md), [ADR-1008](docs/decisions/1008-release-follow-ups-are-jobs-publish-calls.md)).
- `GOVERNANCE.md`, `CODE_OF_CONDUCT.md`, `ROADMAP.md`, `docs/architecture.md` and `docs/assurance-case.md`, which state the project's roles, conduct, direction, design and security requirements, for the OpenSSF Best Practices silver level ([#60](https://github.com/NCodeGroup/Buffers/issues/60)).

### Changed

- Package validation compares every package with the published 5.0.2 package instead of 5.0.0 ([ADR-1001](docs/decisions/1001-each-package-is-validated-against-the-last-released-package.md)).

### Fixed

- Each GitHub release carries its packages, a signed provenance file (`<tag>.intoto.jsonl`) and an SBOM: `publish.yml` calls `.github/workflows/release-provenance.yml` after the push, which never ran for a release `tag-release.yml` published, and a maintainer can backfill an earlier release while its Publish run's packages are kept ([#60](https://github.com/NCodeGroup/Buffers/issues/60), [ADR-1008](docs/decisions/1008-release-follow-ups-are-jobs-publish-calls.md)).

## [5.0.2] - 2026-11-15

### Added

- FsCheck property tests for `StringSegments`, the fixed buffer writers, `BufferFactory` and the cryptographic helpers, with a fixed seed so every run is deterministic ([NCodeGroup/project-template#373](https://github.com/NCodeGroup/project-template/issues/373)).
- The OpenSSF Best Practices passing badge, for project 16727, in the README, and `docs/best-practices-badge.md` ([NCodeGroup/project-template#374](https://github.com/NCodeGroup/project-template/issues/374)).
- Each release is attested with build provenance and carries an SPDX SBOM, from `.github/workflows/release-provenance.yml`, and `SECURITY.md` says how to verify a package with `gh attestation verify`.

### Changed

- The project follows project-template v0.92.0: Nerdbank.GitVersioning is referenced once, by `build/ProjectTemplate.props`, and the test project no longer repeats the template's settings.

## [5.0.1] - 2026-11-14

### Changed

- Package validation compares every package with the published 5.0.0 package instead of 4.1.0, and `CompatibilitySuppressions.xml`, which recorded the 5.0.0 breaking changes against 4.1.0, is gone, so later breaking changes fail the pack ([#38](https://github.com/NCodeGroup/Buffers/issues/38), [ADR-1001](docs/decisions/1001-each-package-is-validated-against-the-last-released-package.md)).

## [5.0.0] - 2026-11-14

### Added

- Public API tracking with `PublicAPI.Shipped.txt` and `PublicAPI.Unshipped.txt`, recording the surface released in 4.1.0.
- `CONTRIBUTING.md`, `SECURITY.md`, architecture decision records in `docs/decisions/` and a Definition of Done gate (`build/dod.ps1`).
- Publishing to nuget.org through trusted publishing: `.github/workflows/publish.yml` tests and packs the tagged commit without any credential, then pushes the packages and symbol packages from the protected `nuget` environment with a short-lived key, and runs when a GitHub release is published or when it is dispatched by hand with a tag ([#25](https://github.com/NCodeGroup/Buffers/issues/25), [ADR-0135](docs/decisions/project-template/0135-packages-are-published-from-a-github-release-through-trusted-publishing.md)).
- An [OpenSSF Scorecard](https://scorecard.dev/viewer/?uri=github.com/NCodeGroup/Buffers) workflow, `.github/workflows/scorecard.yml`, scores the repository's supply-chain practices on each push to `main` and every week, publishes the score that the README's badge shows, and uploads its findings to code scanning ([#41](https://github.com/NCodeGroup/Buffers/issues/41)).
- Changelog sections for the 4.0.0 and 4.1.0 releases ([#25](https://github.com/NCodeGroup/Buffers/issues/25)).
- Unit tests for every public member of `BufferFactory` and `CryptographicOperationsExtensions`, and for the internal `SecureMemory<T>` and `Gen2GcCallback`; and `build/Test-Coverage.ps1`, which CI runs to fail a pull request below 98% line or branch coverage.
- Package versions come from `version.json` through Nerdbank.GitVersioning: a release tag must name the version it holds, and a package built from any other commit carries `-g<commit>` in its version ([ADR-1000](docs/decisions/1000-package-versions-come-from-version-json-through-nerdbank-gitversioning.md)).
- Package validation compares every package with the published 4.1.0 package and fails the pack on a breaking change; `docs/api-compatibility.md` describes how the public API changes ([ADR-1001](docs/decisions/1001-each-package-is-validated-against-the-last-released-package.md)).
- CSharpier formats the code, and `./build/gate.ps1`, which CI and the local gate run, checks the formatting before the Definition of Done ([ADR-1002](docs/decisions/1002-csharpier-formats-the-code-and-every-csharp-file-starts-with-an-spdx-header.md)).
- `BannedSymbols.Encoding.txt` and `BannedSymbols.Buffers.txt` keep shipping code on `SecureEncoding` and `BufferFactory` ([ADR-1003](docs/decisions/1003-shipping-code-takes-buffers-and-encodings-through-bufferfactory-and-secureencoding.md)).
- A package README for nuget.org with installation, an example and links to the full documentation.
- Coverage on Codecov: on each push to `main`, CI uploads the Cobertura report that `build/Test-Coverage.ps1 -ReportDirectory` keeps to [Codecov](https://codecov.io/gh/NCodeGroup/Buffers) through OIDC, without a stored token, and both READMEs show its coverage badge ([#40](https://github.com/NCodeGroup/Buffers/issues/40)).
- The C# samples in both READMEs are tests in `tests/NCode.Buffers.Tests`, where each one compiles and runs, and [MarkdownSnippets](https://github.com/SimonCropp/MarkdownSnippets) copies them into the READMEs; `./build/gate.ps1`, which CI runs, fails when a README's sample differs from its test, and the quick start is a complete `Signatures` class with its `using` directives ([#42](https://github.com/NCodeGroup/Buffers/issues/42), [ADR-1005](docs/decisions/1005-readme-samples-are-compiled-tests-that-markdownsnippets-copies-into-the-readmes.md)).

### Changed

- `AssemblyVersion` now moves only with the major version; `FileVersion` and `InformationalVersion` keep the exact version. Earlier releases set `AssemblyVersion` to the full version, such as `4.1.0.0`; the 4.x line keeps `4.1.0.0`, so an application built against 4.1.0 still loads later 4.x releases.
- Internal analyzer clean-up (suppressions with justifications and a discarded `Gen2GcCallback` instance); behavior and public API are unchanged.
- Project updated from project-template v0.41.0 to v0.86.1 (build, CI and contribution tooling) ([#26](https://github.com/NCodeGroup/Buffers/issues/26)).
- A published GitHub release starts `publish.yml`, which pushes the packages to nuget.org; `AGENTS.md` sets `release: tag+release`, which has each release tagged and published as its pull request merges ([#25](https://github.com/NCodeGroup/Buffers/issues/25), [ADR-0016](docs/decisions/project-template/0016-releases-are-tagged-and-published-when-their-pull-request-merges.md)).
- `SECURITY.md`, `CONTRIBUTING.md`, `AGENTS.md` and the README describe the new release path ([#25](https://github.com/NCodeGroup/Buffers/issues/25)).
- `BufferFactory` is no longer excluded from code coverage, and `SequenceExtensions` no longer carries exception handlers that no input can reach; behavior and public API are unchanged.
- Every C# file starts with the two-line SPDX header instead of the Apache-2.0 preamble, and the build enforces it ([ADR-1002](docs/decisions/1002-csharpier-formats-the-code-and-every-csharp-file-starts-with-an-spdx-header.md)).
- The solution file is `NCode.Buffers.slnx`, and Source Link comes from the .NET SDK instead of the `Microsoft.SourceLink.GitHub` package.
- The library's source is in `src/NCode.Buffers` and its tests are in `tests/NCode.Buffers.Tests`, as the project template lays out .NET projects; the package and its public API are unchanged ([#34](https://github.com/NCodeGroup/Buffers/issues/34)).
- This release is 5.0.0, and its assemblies carry `AssemblyVersion` 5.0.0.0 ([#35](https://github.com/NCodeGroup/Buffers/issues/35), [ADR-1000](docs/decisions/1000-package-versions-come-from-version-json-through-nerdbank-gitversioning.md)).
- The README opens with installation, a quick start and a table for choosing a type, and adds security notes on what pinning and zeroing do and don't guarantee; the package description no longer calls string splitting zero-allocation, neither README nor the description names a .NET version (a badge reads the target framework from the project file), and the package icon is the current NCode mark.
- **Breaking:** `SecureMemoryPool<T>`, `SecureArrayLifetime<T>`, `SecureSpanLifetime<T>`, `CryptographicOperations.ZeroMemory<T>` and `FixedTimeEquals<T>`, `BufferFactory.Rent<T>`, `CreatePinnedArray<T>` and `CreatePooledBufferWriter<T>`, `Span<T>.GetSecureLifetime()` and the `Sequence<T>` extensions require `T : unmanaged` instead of `T : struct`, so a `T` with reference fields fails to compile instead of throwing `ArgumentException` at run time; code that passes such a `T` with `isSensitive: false` uses `MemoryPool<T>.Shared` or `new Sequence<T>()` directly ([#45](https://github.com/NCodeGroup/Buffers/issues/45), [ADR-1006](docs/decisions/1006-the-secure-apis-constrain-their-element-type-to-unmanaged.md)).

### Removed

- The `Commit attribution` CI check and the `.githooks/commit-msg` hook: agent attribution is avoided, not enforced ([ADR-0018](docs/decisions/project-template/0018-agent-attribution-is-avoided-not-enforced.md)).
- `.github/workflows/main.yml`: its build and test duplicated `ci.yml`, and its publish job and the `NUGET_APIKEY` secret it used are replaced by `publish.yml`; delete the secret from the repository settings ([#25](https://github.com/NCodeGroup/Buffers/issues/25)).
- **Breaking:** The `net8.0` target framework, because .NET 8 left Microsoft support on 2026-11-10: the package targets `net10.0` only, so applications on .NET 8 stay on 4.x and move to .NET 10 to take 5.0 ([#35](https://github.com/NCodeGroup/Buffers/issues/35), [ADR-1004](docs/decisions/1004-the-package-targets-only-supported-lts-dotnet-versions.md)).

### Fixed

- `BufferFactory.CreatePinnedArray`, `CreatePooledBufferWriter` and `CreateArrayBufferWriter` throw `ArgumentOutOfRangeException` for a negative length, a negative `minimumSpanLength` or a non-positive `initialCapacity`, as their documentation says; they threw `OverflowException` or `ArgumentException`, or accepted a negative `minimumSpanLength`.
- `SecureMemoryPool<T>` pools buffers of `PageSize` (4096) bytes for every `T`, as its documentation says. It pooled `PageSize` elements, so a `SecureMemoryPool<int>` pinned 16 KB per buffer, it measured `char` and `bool` by their marshaled size, and a request whose byte count overflowed `int` could get a pooled buffer smaller than it asked for.
- The package carries its description and tags again: `NCode.Buffers/project.props`, which held them, was no longer imported once the `NCode.ProjectSettings.Scaffold` package was removed.
- The README's samples for `FixedSpanBufferWriter<T>`, `FixedMemoryBufferWriter<T>`, `MemorySegment<T>` and `SecureEncoding` compile.
- The README's "Choosing a type" tables fit GitHub's README column instead of cutting off their last column.
- The XML documentation of `StringSegments` and the `SplitSegments` extensions no longer calls splitting allocation-free: it says each split allocates one segment object per substring and `foreach` allocates an enumerator, and shows how to walk the segments without one; the `SplitSegments` example prints each segment's text instead of its type name ([#44](https://github.com/NCodeGroup/Buffers/issues/44)).
- `SequenceExtensions.GetSpanLease` no longer disposes the sequence it reads when the data is in one segment: disposing the lease left a `Sequence<T>` or pooled buffer writer reset to length 0, as its documentation says it does not ([#43](https://github.com/NCodeGroup/Buffers/issues/43)).

## [4.1.0] - 2026-01-21

### Added

- `CreateArrayBufferWriter` methods on `BufferFactory` for simple, non-pooled buffer writers.

## [4.0.0] - 2026-01-16

### Added

- First release after consolidating several projects into NCode.Buffers.

[Unreleased]: https://github.com/NCodeGroup/Buffers/compare/v5.10.0...HEAD
[5.10.0]: https://github.com/NCodeGroup/Buffers/compare/v5.9.0...v5.10.0
[5.9.0]: https://github.com/NCodeGroup/Buffers/compare/v5.8.1...v5.9.0
[5.8.1]: https://github.com/NCodeGroup/Buffers/compare/v5.8.0...v5.8.1
[5.8.0]: https://github.com/NCodeGroup/Buffers/compare/v5.7.1...v5.8.0
[5.7.1]: https://github.com/NCodeGroup/Buffers/compare/v5.7.0...v5.7.1
[5.7.0]: https://github.com/NCodeGroup/Buffers/compare/v5.6.1...v5.7.0
[5.6.1]: https://github.com/NCodeGroup/Buffers/compare/v5.6.0...v5.6.1
[5.6.0]: https://github.com/NCodeGroup/Buffers/compare/v5.5.0...v5.6.0
[5.5.0]: https://github.com/NCodeGroup/Buffers/compare/v5.4.0...v5.5.0
[5.4.0]: https://github.com/NCodeGroup/Buffers/compare/v5.3.2...v5.4.0
[5.3.2]: https://github.com/NCodeGroup/Buffers/compare/v5.3.1...v5.3.2
[5.3.1]: https://github.com/NCodeGroup/Buffers/compare/v5.3.0...v5.3.1
[5.3.0]: https://github.com/NCodeGroup/Buffers/compare/v5.2.5...v5.3.0
[5.2.5]: https://github.com/NCodeGroup/Buffers/compare/v5.2.4...v5.2.5
[5.2.4]: https://github.com/NCodeGroup/Buffers/compare/v5.2.3...v5.2.4
[5.2.3]: https://github.com/NCodeGroup/Buffers/compare/v5.2.2...v5.2.3
[5.2.2]: https://github.com/NCodeGroup/Buffers/compare/v5.2.1...v5.2.2
[5.2.1]: https://github.com/NCodeGroup/Buffers/compare/v5.2.0...v5.2.1
[5.2.0]: https://github.com/NCodeGroup/Buffers/compare/v5.1.3...v5.2.0
[5.1.3]: https://github.com/NCodeGroup/Buffers/compare/v5.1.2...v5.1.3
[5.1.2]: https://github.com/NCodeGroup/Buffers/compare/v5.1.1...v5.1.2
[5.1.1]: https://github.com/NCodeGroup/Buffers/compare/v5.1.0...v5.1.1
[5.1.0]: https://github.com/NCodeGroup/Buffers/compare/v5.0.3...v5.1.0
[5.0.3]: https://github.com/NCodeGroup/Buffers/compare/v5.0.2...v5.0.3
[5.0.2]: https://github.com/NCodeGroup/Buffers/compare/v5.0.1...v5.0.2
[5.0.1]: https://github.com/NCodeGroup/Buffers/compare/v5.0.0...v5.0.1
[5.0.0]: https://github.com/NCodeGroup/Buffers/compare/v4.1.0...v5.0.0
[4.1.0]: https://github.com/NCodeGroup/Buffers/compare/v4.0.0...v4.1.0
[4.0.0]: https://github.com/NCodeGroup/Buffers/releases/tag/v4.0.0
