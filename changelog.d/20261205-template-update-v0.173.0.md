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
