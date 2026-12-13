### Added

- The package is trim and native AOT compatible: its assembly is marked trimmable and AOT compatible, so the trim,
  single-file and AOT analyzers check every build, and CI publishes a smoke application with `PublishAot` that uses
  the secrets, the buffer writers, the text helpers and the secure pool, with the `Sequence<T>` of its dependency, in
  a native binary.
  ([ADR-1037](docs/decisions/1037-the-package-is-trim-and-native-aot-compatible-checked-by-a-published-smoke-application.md))
