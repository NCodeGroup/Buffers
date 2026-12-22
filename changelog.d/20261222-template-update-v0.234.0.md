### Changed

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
