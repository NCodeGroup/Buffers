### Changed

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
