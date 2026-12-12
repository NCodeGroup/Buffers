### Changed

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
