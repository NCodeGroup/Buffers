### Changed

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
