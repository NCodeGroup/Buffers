### Changed

- The documentation site is built with NCodeGroup/docs v0.26.0: the navigation and the "On this page" index are
  rails at the window's edges with the text column between them, the landing page's headline is the page's title,
  and the layout check publishes the site only once every page passes
  ([ADR-1024](docs/decisions/1024-ncodegroup-docs-releases-are-taken-without-a-cooldown-during-the-build-out.md)).
- Every sidebar label of the documentation site fits on one line, and the concept pages set their run-in labels in
  italic, as the toolchain's guidance for calm reading says.
