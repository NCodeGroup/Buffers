# 1037. The package is trim and native AOT compatible, checked by a published smoke application

- **Status:** Accepted
- **Date:** 2026-12-13
- **Deciders:** NCode Group

## Context

An application that publishes with trimming or native AOT gets a warning for each library whose code the trimmer or the
AOT compiler cannot analyze, and a library that doesn't say it is compatible leaves each consumer to find out.
NCode.Buffers is one assembly with one package dependency, Nerdbank.Streams, whose `Sequence<T>` the pooled buffer
writers return ([ADR-1017](1017-the-pooled-buffer-writers-return-nerdbank-streams-sequence.md)). Its code uses no
reflection, dynamic code generation or run-time type construction: it pins arrays, views memory as bytes with
`MemoryMarshal` and `Unsafe`, keeps a weak `GCHandle` for the secure pool's trim callback, and reports metrics through
one static `Meter` ([ADR-1030](1030-the-secure-pool-reports-metrics-through-one-static-meter.md)), so the analyzers
find nothing to report. The claim needs two checks: the analyzers, which read every line of the library, and a native
binary, which shows that the library and its dependency run once the compiler has trimmed and compiled them ahead of
time.

## Decision

**The package is trim and native AOT compatible: its project sets `IsTrimmable` and `IsAotCompatible`, a trim or AOT
analyzer warning fails the build, and a smoke application published with `PublishAot` runs in CI.**

1. `src/NCode.Buffers/NCode.Buffers.csproj` sets `IsTrimmable` and `IsAotCompatible`, which turn on the trim,
   single-file and AOT analyzers and mark the assembly trimmable and AOT compatible. Warnings are errors in every
   project ([ADR-0100](project-template/0100-warnings-are-errors-in-every-project.md)), so a finding is fixed in the
   code and never suppressed. A member that cannot be made compatible is annotated with `RequiresUnreferencedCode` or
   `RequiresDynamicCode` and its reason.
2. `tests/NCode.Buffers.AotSmoke` is a console application that uses each family of the API whose behavior could
   break when the code is trimmed or compiled ahead of time: the secret holders and the zeroing helpers, the pooled,
   contiguous and fixed-size writers, the stream and the text builder, the text helpers, and the secure pool with its
   metrics and its trim after a collection. The pooled writer check runs the dependency's `Sequence<T>`. It takes
   buffers from `BufferFactory` and encodings from `SecureEncoding`, as shipping code does
   ([ADR-1003](1003-shipping-code-takes-buffers-and-encodings-through-bufferfactory-and-secureencoding.md)), and
   exits 0 only when every check passes. It is not a test project, so `dotnet test` skips it, and it is not packed.
3. `build/Test-Aot.ps1` publishes the smoke application with `PublishAot` for the current platform, which fails on
   any compiler warning, and runs the native binary. CI's `build-and-test` job runs it after the gate.
   `build/gate.ps1` does not, because publishing needs the platform's native toolchain, which a contributor's machine
   may lack.

## Options considered

- Setting the properties alone. Rejected: the analyzers report nothing, and nothing shows the library and its
  dependency run after the compiler has trimmed them.
- Running the unit tests as a native AOT binary. Rejected: the test host and the test frameworks use reflection, so a
  published test project would test the frameworks, not the library.
- Publishing the smoke application in `build/gate.ps1`. Rejected: every contributor and every agent would need the
  native toolchain to pass the local gate, and CI covers it with a step of its own.
- The properties, plus a smoke application that CI publishes and runs (chosen).

## Consequences

- A change that adds reflection, dynamic code or a dependency that needs either fails the build or the smoke
  application.
- A family of the API that the library gains gets a check in the smoke application.
- A Nerdbank.Streams release that adds a trim or AOT warning fails the smoke application's publish, so the pull
  request that takes it fails CI.
- The CI runner installs the native toolchain for its platform, `clang` and `zlib1g-dev` on Linux, before it
  publishes.
- Package validation against the last published package is unaffected: the properties add assembly metadata and no
  member.

## References

- `src/NCode.Buffers/NCode.Buffers.csproj`, `tests/NCode.Buffers.AotSmoke`, `build/Test-Aot.ps1`,
  `.github/workflows/ci.yml`
- [Prepare .NET libraries for trimming](https://learn.microsoft.com/en-us/dotnet/core/deploying/trimming/prepare-libraries-for-trimming)
- [Create native AOT compatible libraries](https://learn.microsoft.com/en-us/dotnet/core/deploying/native-aot/libraries)
- [Native AOT deployment prerequisites](https://learn.microsoft.com/en-us/dotnet/core/deploying/native-aot/#prerequisites)
- NCodeGroup/Secrets issue [#103](https://github.com/NCodeGroup/Secrets/issues/103), whose approach this record
  follows
