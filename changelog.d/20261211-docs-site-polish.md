### Added

- `build/Assert-SiteCodeWraps.ps1`, which `build/gate.ps1` runs, fails a documentation site page with a code block
  that does not wrap its long lines, and `build/Test-SitePageText.ps1` shows that a change of a page's presentation
  kept every word.
- The documentation site's navigation links the API map's terms, and its page for a missing address lists four pages
  to start from.

### Changed

- The documentation site's code blocks wrap their long lines instead of scrolling sideways.
- The documentation site's landing page leads to every guide from "Find your situation", and "Start here" leads to
  "Which buffer?".
- The documentation site's "Related" cards stand in one row, or two by two, and name each page by its title; its
  guides link the guides that cover what they mention, and a few sentences of its concept pages read more clearly.
