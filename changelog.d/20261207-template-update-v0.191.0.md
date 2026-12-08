### Changed

- The project follows project-template v0.191.0: planning and re-planning run on Opus and every other stage on
  Sonnet, as `AGENTS.md` says; a run that opens or waits on a pull request watches it and fixes what blocks it, and
  `/run-issues` and `/run-epic` take `parallel:<n>`; `dotnet pack`, and with it `./build/gate.ps1` and CI, fails with
  `PT0205` on a packable project whose description is empty or the SDK's default; `.github/workflows/raise-baseline.yml`
  writes a new major version's suppressions again through `./build/Update-Baseline.ps1 -RegenerateSuppressions` and
  closes the issue and deletes the branch of each earlier raise; `build/Update-PublicApi.ps1` keeps the
  `PublicAPI.Unshipped.txt` lines `dotnet format` drops; the state script prints `unshipped-api` and `releasing`; a
  follow-up only a person can do is filed with the `needs-person` label; `AGENTS.md` says a plan writes its changelog
  entries to a file in `changelog.d/`; `CONTRIBUTING.md` names the PowerShell 7.6 floor once; and the decision
  records' Writing Rules name a pinned version by the file that pins it
  ([ADR-0096](docs/decisions/project-template/0096-a-regenerated-copy-counts-as-its-source-and-a-filter-run-stops-on-its-own-protected-paths.md),
  [ADR-0097](docs/decisions/project-template/0097-planning-runs-on-opus-and-every-other-stage-on-sonnet.md),
  [ADR-0098](docs/decisions/project-template/0098-runs-watch-their-pull-requests-fix-what-blocks-them-and-run-independent-work-side-by-side.md),
  [ADR-0099](docs/decisions/project-template/0099-epic-workers-reach-their-storys-repositories-and-person-only-work-stays-off-the-epic.md),
  [ADR-0204](docs/decisions/project-template/0204-a-package-that-publishes-the-sdks-default-description-is-named.md),
  [ADR-0205](docs/decisions/project-template/0205-a-package-without-a-description-of-its-own-fails-its-pack.md),
  [NCodeGroup/project-template#850](https://github.com/NCodeGroup/project-template/issues/850),
  [NCodeGroup/project-template#891](https://github.com/NCodeGroup/project-template/issues/891),
  [NCodeGroup/project-template#897](https://github.com/NCodeGroup/project-template/issues/897),
  [NCodeGroup/project-template#907](https://github.com/NCodeGroup/project-template/issues/907),
  [NCodeGroup/project-template#914](https://github.com/NCodeGroup/project-template/issues/914),
  [NCodeGroup/project-template#916](https://github.com/NCodeGroup/project-template/issues/916),
  [NCodeGroup/project-template#925](https://github.com/NCodeGroup/project-template/issues/925),
  [NCodeGroup/project-template#926](https://github.com/NCodeGroup/project-template/issues/926),
  [NCodeGroup/project-template#927](https://github.com/NCodeGroup/project-template/issues/927),
  [NCodeGroup/project-template#943](https://github.com/NCodeGroup/project-template/issues/943),
  [NCodeGroup/project-template#961](https://github.com/NCodeGroup/project-template/issues/961)).
