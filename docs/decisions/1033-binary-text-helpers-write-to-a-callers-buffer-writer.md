# 1033. Binary text helpers write to a caller's buffer writer

- **Status:** Accepted
- **Date:** 2026-11-29
- **Deciders:** NCode Group
- **Amends:** ADR-1027, for output that goes to a caller's buffer writer instead of a rental.

## Context

ADR-1027's helpers rent their output and return its owner. A caller whose output goes to an `IBufferWriter<T>` (a
`PipeWriter`, a `Sequence<T>` from `CreatePooledBufferWriter`, a `ContiguousBufferWriter<T>`) rents, converts, copies
into the writer and disposes, or calls `System.Buffers.Text.Base64Url` itself, sizes the writer's span by hand and
loses `Base64UrlStrict`.

Input that arrives as a `ReadOnlySequence<T>`, as a pipe gives it, has no BCL Base64 or hex method; NCode.Base64Url's
`ReadOnlySequence<T>` and `IBufferWriter<T>` overloads have no BCL counterpart
([NCodeGroup/Base64Url#43](https://github.com/NCodeGroup/Base64Url/issues/43)).
Lenient `Base64Url` and `Base64` skip whitespace, so a 4-character block can straddle segments with any amount of
whitespace between.

## Decision

**`BinaryTextEncoding.WriteEncoded` and `WriteDecoded` write the result in any `BinaryTextFormat` to a caller's
`IBufferWriter<T>`, or to any writer passed by `ref`, from a span or a `ReadOnlySequence<T>`, with one `GetSpan` and one
`Advance`, and return the number of elements written.**

- The names and the argument order mirror `RentEncoded` and `RentDecoded`: the input, the format, `isSensitive` on the
  sequence overloads, then the writer.
- The writer is a plain `IBufferWriter<T>`, as
  `System.Text.EncodingExtensions.GetBytes(Encoding, ReadOnlySpan<char>, IBufferWriter<byte>)` takes, and, as
  [ADR-1034](1034-the-public-api-takes-every-kind-of-memory-destination-ref-structs-included.md) says, each overload
  has a generic twin that takes `ref TWriter writer` where `TWriter : IBufferWriter<T>, allows ref struct`, for a ref
  struct writer such as `FixedSpanBufferWriter<T>`, a struct writer, or a caller's span through
  `GetFixedBufferWriter()`.
- A multi-segment sequence is joined once with `ReadOnlySequence<T>.GetSpanLease(isSensitive)`, zeroed when it is
  sensitive and returned before the method returns; a single-segment one uses its span.
- A null writer (`ArgumentNullException`) and an undefined format (`ArgumentOutOfRangeException`) throw before
  `GetSpan` or any rental
  ([ADR-1021](1021-a-negative-length-or-size-throws-argumentoutofrangeexception-before-anything-is-allocated.md)).
- A failed decode throws `FormatException` with `RentDecoded`'s messages, including the strict ones
  [ADR-1031](1031-a-strict-base64url-format-decodes-only-the-canonical-unpadded-text-jose-requires.md)
  gives `Base64UrlStrict`, does not advance the writer, and zeroes the whole span the writer handed out with
  `CryptographicOperations.ZeroMemory`
  ([ADR-1016](1016-zeroing-and-fixed-time-comparison-call-cryptographicoperations.md)).
- The methods zero nothing they write: the writer's memory is the caller's.

## Options considered

- **Rent, convert and copy.** Rejected: a second buffer and a copy per call, and the secret in two places.
- **Only a generic `ref TWriter` overload.** Rejected: a `using var` writer and a property such as a `PipeWriter` can't
  be passed by `ref`, so a class writer keeps the plain overload
  ([ADR-1034](1034-the-public-api-takes-every-kind-of-memory-destination-ref-structs-included.md)).
- **Stream segment by segment with `isFinalBlock`.** Rejected: carry logic for four formats across whitespace is more
  code and risk than one rental.
- **`Try…` methods that fill a caller's span.** Rejected as in ADR-1027, and the BCL's `Base64Url.TryEncodeToChars` and
  `TryDecodeFromChars` cover the lenient case.
- **`Write…` methods taking an `IBufferWriter<T>`, each with a generic `ref TWriter` twin** (chosen).

## Consequences

- Output streams into a pipe or a pooled writer with no rental and copy, `Base64UrlStrict` included.
- A multi-segment sequence costs one rental the size of the input.
- A secret written to a writer that doesn't zero, such as a `PipeWriter` or an `ArrayBufferWriter<T>`, stays in its
  memory, so a secret goes to a writer from `BufferFactory` with `isSensitive: true`.
- ADR-1027's rule still holds for output kept in a rental.

## References

- [`src/NCode.Buffers/BinaryTextEncoding.cs`](../../src/NCode.Buffers/BinaryTextEncoding.cs)
- [`src/NCode.Buffers/SequenceExtensions.cs`](../../src/NCode.Buffers/SequenceExtensions.cs)
- [ADR-1027](1027-text-base64-hex-and-random-helpers-rent-their-output-and-return-its-owner.md): text, Base64, hex and
  random helpers rent their output and return its owner.
- [ADR-1031](1031-a-strict-base64url-format-decodes-only-the-canonical-unpadded-text-jose-requires.md): a strict
  Base64url format decodes only the canonical unpadded text JOSE requires.
- [ADR-1034](1034-the-public-api-takes-every-kind-of-memory-destination-ref-structs-included.md): the public API takes
  every kind of memory destination, ref structs included.
- https://github.com/NCodeGroup/Buffers/issues/140
