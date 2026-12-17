### Changed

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
