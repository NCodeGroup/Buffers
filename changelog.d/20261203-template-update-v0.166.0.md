### Changed

- The project follows project-template v0.166.0: `.template/Publish-Release.ps1 -Notes <version> -OutFile <file>`
  writes a version's release notes from `CHANGELOG.md` and `changelog.d/` and tags and publishes nothing, and
  `changelog.d/README.md` says that a workflow or script of the project's own that publishes a release reads its
  notes that way; under `release: none`, `-Fold` also writes each entry file no release published into
  `## [Unreleased]`; and the comments above the step that reads whether the repository is public, in
  `scorecard.yml`, `dependency-review.yml` and `tag-release.yml`, say where a project lists its own copies of that
  step
  ([ADR-0087](docs/decisions/project-template/0087-notes-come-from-publish-release-and-release-none-folds-every-entry-file.md),
  [NCodeGroup/project-template#771](https://github.com/NCodeGroup/project-template/issues/771),
  [NCodeGroup/project-template#772](https://github.com/NCodeGroup/project-template/issues/772),
  [NCodeGroup/project-template#773](https://github.com/NCodeGroup/project-template/issues/773),
  [NCodeGroup/project-template#774](https://github.com/NCodeGroup/project-template/issues/774)).
