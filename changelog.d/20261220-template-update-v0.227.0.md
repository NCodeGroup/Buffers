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
