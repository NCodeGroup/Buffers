# Public API compatibility

NCode.Buffers is a published library: once a release ships a `public` type or member, it is a contract every consumer
depends on. The rules are project-template
[ADR-0131](decisions/project-template/0131-public-api-is-tracked-and-evolves-compatibly.md) and
[ADR-0136](decisions/project-template/0136-packages-follow-semantic-versioning-and-the-assembly-version-moves-only-with-the-major.md):

- A shipped public surface evolves additively. A new type, member or overload is additive; changing an existing
  signature is breaking, so add an overload instead.
- Required inputs are constructor parameters; optional inputs are `init` properties.
- Deprecate with `[Obsolete]` in a minor version and remove in the next major version.
- Nullability is part of the signature: changing `string` to `string?` on the public surface is a tracked, potentially
  breaking change.

## What checks it

1. The PublicAPI analyzer (`RS0016` for a symbol that is not listed, `RS0017` for a listed symbol that is gone) compares
   the compiled public symbols against `src/NCode.Buffers/PublicAPI.Shipped.txt` and `src/NCode.Buffers/PublicAPI.Unshipped.txt`
   on every build.
2. Package validation (`CP` diagnostics) compares the package with the one `PackageValidationBaselineVersion` names, on
   every `dotnet pack`: `./build/gate.ps1`, CI and `publish.yml`
   ([ADR-1001](decisions/1001-each-package-is-validated-against-the-last-released-package.md)).

## Changing the public API

1. Run `./build/Update-PublicApi.ps1`, and review the `PublicAPI.Unshipped.txt` diff in the pull request.
2. A removal is a `*REMOVED*` line in `PublicAPI.Unshipped.txt`, allowed only in a new major version.
3. Raise `version` in `version.json`
   ([ADR-1000](decisions/1000-package-versions-come-from-version-json-through-nerdbank-gitversioning.md)): the next
   minor version for an addition, the next major version for a break.

## Releasing

The release change runs `./build/Update-PublicApi.ps1 -Release` and sets `version.json` to the release version. After
the push to nuget.org, `publish.yml` calls `.github/workflows/raise-baseline.yml`, which waits until nuget.org lists the
release, then pushes the branch `baseline-<version>`, which sets `PackageValidationBaselineVersion` in
`src/NCode.Buffers/NCode.Buffers.csproj` to it, and opens an issue whose link opens that branch's pull request with
its title and description filled in. Open the pull request from that link: opening it starts CI and NCode Review's
review, and merging it closes the issue. Each raise also closes the issue of every earlier raise and deletes its
branch, unless a pull request from that branch is open
(project-template [ADR-0150](decisions/project-template/0150-a-workflow-raises-the-package-validation-baseline-after-each-release.md)
and [ADR-0151](decisions/project-template/0151-release-follow-ups-are-jobs-publish-calls.md)).
`./build/Update-Baseline.ps1 -Version <version>` makes the same raise by hand.

To prove the comparison with a local pack, delete each `Microsoft.NET.ApiCompat.ValidatePackage.semaphore` file
under the project folders first: the SDK's `RunPackageValidation` target skips a pack whose inputs haven't changed,
and a baseline given only on the command line, such as `-p:PackageValidationBaselineVersion=<version>`, is no
input, while a raise written to `src/NCode.Buffers/NCode.Buffers.csproj` changes one, so only the command-line
form skips the comparison; CI packs in a fresh checkout, which holds no such file. A restore right after nuget.org
published the baseline version can fail with `NU1102: Unable to find package <id> with version (= <version>)`
while NuGet's HTTP cache still holds the package's older version list: `dotnet restore --no-http-cache` reads it again.

An intended break in a new major version is recorded with
`dotnet pack src/NCode.Buffers -p:ApiCompatGenerateSuppressionFile=true`, which writes
`src/NCode.Buffers/CompatibilitySuppressions.xml`. That file is reviewed like the API diff. When `./build/Update-Baseline.ps1`
raises the baseline to the new major's first release, it removes the baseline suppressions, the entries with
`<IsBaselineSuppression>true</IsBaselineSuppression>` and the `PKV006` and `PKV007` entries for a dropped target framework,
which then match nothing and which package validation rejects as unnecessary. It keeps any suppression between the package's
own target frameworks and deletes the file when nothing is left. Remove them the same way when you raise the baseline by hand.
`./build/Update-Baseline.ps1 -RegenerateSuppressions` then packs `src/NCode.Buffers` once with
`ApiCompatGenerateSuppressionFile=true`, so the suppressions the default branch's changes since that release need are
written again and the raise still packs; `.github/workflows/raise-baseline.yml` passes it.

## Hand-editing PublicAPI files

Prefer the code fix the IDE offers; when editing the `.txt` by hand, the non-obvious cases are:

- **Interface variance is not written:** list `IFoo<TJob>`, never `IFoo<in TJob>` (otherwise `RS0016` for the real
  symbol **and** `RS0017` for the annotated line).
- **`record class` (non-positional):** list the type and each `.Prop.get` / `.Prop.init`; do **not** list a
  `Type.Type() -> void` constructor line (the analyzer excludes the implicit parameterless ctor — `RS0017` if present).
- **`readonly record struct` (non-positional):** **do** list `Type.Type() -> void`, plus the properties. Compiler-synthesized
  record members (`Equals`/`GetHashCode`/`ToString`/`Deconstruct`/`PrintMembers`/`with`/operators) are never listed.
- **Extension blocks** (C# `extension(Receiver)` members) need the class and the block marker
  `Ns.Class.extension(Receiver!)` (easy to forget → `RS0016`), then two lines for each member: the member line, such
  as `Ns.Class.extension(Receiver!).Member<T>() -> ReturnType!`, and its static form, such as
  `static Ns.Class.Member<T>(this Receiver! receiver) -> ReturnType!`. `./build/Update-PublicApi.ps1` writes both.
- **Experimental APIs:** an entry starts with the API's diagnostic ID in brackets, `[<ID>]`, on every member the
  `ExperimentalAttribute` covers, a type's members included, so adding or removing the attribute on a shipped API
  replaces its entries: `./build/Update-PublicApi.ps1` adds the new entries and the `*REMOVED*` line of each shipped
  one they replace.
- **Fastest reliable path:** write the best guess, build, and let `RS0016` (missing) / `RS0017` (extra or wrong)
  dictate the exact text.
