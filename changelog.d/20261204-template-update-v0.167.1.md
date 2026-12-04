### Changed

- The project follows project-template v0.167.1: `/run-epic` asks once, before its first action, whether to run one
  pass or run on autopilot, `mode:pass` or `mode:autopilot` in the request answers it up front, and a Claude Code
  cloud session's hourly check-in runs one pass with `mode:pass`; and a pull request that a renumber or merge step
  merged the default branch into lands with a merge commit, else a squash, never by rebasing
  ([ADR-0088](docs/decisions/project-template/0088-the-epic-runner-asks-once-whether-to-run-one-pass-or-run-on-autopilot.md),
  [ADR-0089](docs/decisions/project-template/0089-a-pull-request-holding-a-merge-of-the-default-branch-never-lands-by-rebasing.md),
  [NCodeGroup/project-template#776](https://github.com/NCodeGroup/project-template/issues/776),
  [NCodeGroup/project-template#778](https://github.com/NCodeGroup/project-template/issues/778)).
