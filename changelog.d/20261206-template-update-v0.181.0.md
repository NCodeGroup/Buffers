### Changed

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
