### Changed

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
