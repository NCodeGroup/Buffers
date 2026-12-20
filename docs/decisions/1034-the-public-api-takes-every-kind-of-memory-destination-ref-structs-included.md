# 1034. The public API takes every kind of memory destination, ref structs included

- **Status:** Accepted (amended by 1035)
- **Date:** 2026-11-29
- **Deciders:** NCode Group

## Context

The library ships ref struct writers and buffers (`FixedSpanBufferWriter<T>`, `PooledTextBuilder`,
`SecureSpanLifetime<T>`) and helpers that write to caller memory, such as the `BinaryTextEncoding.Write…` methods of
[ADR-1033](1033-binary-text-helpers-write-to-a-callers-buffer-writer.md). A ref struct can't convert to an interface,
so a parameter typed `IBufferWriter<T>` refuses
[`FixedSpanBufferWriter<T>`](../../src/NCode.Buffers/FixedSpanBufferWriter.cs); a mutable struct writer passed as an
interface is boxed, and the caller's copy never sees its `Advance`.

C# 13's `allows ref struct` anti-constraint lets a generic type parameter take a ref struct, and the BCL uses it, for
example on `SpanAction<T, TArg>` and `string.Create`. [`Secret.Create<T, TState>`](../../src/NCode.Buffers/Secret.cs)
and [`PooledTextBuilder.Append<T>`](../../src/NCode.Buffers/PooledTextBuilder.cs) don't, so a span can't be the state,
and a ref struct can't be the formatted value.

## Decision

**A method of the public API that writes to caller memory takes every kind of destination: a class `IBufferWriter<T>`
through a plain overload, and any writer, ref structs and mutable structs included, through a generic overload that
takes `ref TWriter writer` where `TWriter : IBufferWriter<T>, allows ref struct`.**

- The generic overload sits beside the plain one, with the same arguments except the writer, as
  [`BinaryTextEncoding`](../../src/NCode.Buffers/BinaryTextEncoding.cs) does for `WriteEncoded` and `WriteDecoded`.
- A caller's span is a destination through `span.GetFixedBufferWriter()` and the `ref` overload, so
  [ADR-1027](1027-text-base64-hex-and-random-helpers-rent-their-output-and-return-its-owner.md)'s rule against `Try…`
  methods still holds.
- A generic type parameter for a value the method only passes on or calls through its constraint, and never boxes or
  stores, carries `allows ref struct`, as `Secret.Create<T, TState>`'s `TState` and `PooledTextBuilder.Append<T>`'s `T`
  do.
- Element type parameters of spans and memory stay `unmanaged` or `struct`, since a span can't hold a ref struct.
- A generic overload checks a null writer with `is null` and throws `ArgumentNullException`, because
  `ArgumentNullException.ThrowIfNull` takes an `object`, which a ref struct can't convert to.

## Options considered

- **An `IBufferWriter<T>` parameter alone.** Rejected: it refuses ref struct writers and boxes struct writers.
- **Only the generic `ref TWriter` overload.** Rejected: a `using var` writer and a property such as a `PipeWriter`
  can't be passed by `ref`, so class writers keep the plain overload.
- **A generic `TWriter writer` passed by value.** Rejected: a struct writer's `Advance` changes a copy, so the caller's
  writer never moves.
- **`Try…` methods that fill a caller's span.** Rejected as in ADR-1027, since a span goes through
  `GetFixedBufferWriter()`.
- **Plain and generic `ref` overloads side by side** (chosen).

## Consequences

- A method that writes to caller memory has twice the overloads.
- A ref struct writer, a struct writer and a `stackalloc` span all work with no heap allocation.
- Adding `allows ref struct` to an existing parameter widens what callers can pass and breaks no caller.
- Reviews check new public methods against this rule.

## References

- [ADR-1027](1027-text-base64-hex-and-random-helpers-rent-their-output-and-return-its-owner.md): text, Base64, hex and
  random helpers rent their output and return its owner.
- [ADR-1033](1033-binary-text-helpers-write-to-a-callers-buffer-writer.md): binary text helpers write to a caller's
  buffer writer.
- [`src/NCode.Buffers/BinaryTextEncoding.cs`](../../src/NCode.Buffers/BinaryTextEncoding.cs)
- [`src/NCode.Buffers/FixedSpanBufferWriter.cs`](../../src/NCode.Buffers/FixedSpanBufferWriter.cs)
- [`src/NCode.Buffers/Secret.cs`](../../src/NCode.Buffers/Secret.cs)
- [`src/NCode.Buffers/PooledTextBuilder.cs`](../../src/NCode.Buffers/PooledTextBuilder.cs)
- [NCodeGroup/Buffers#140](https://github.com/NCodeGroup/Buffers/issues/140)
