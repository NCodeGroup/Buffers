# 1035. Binary text helpers cover spans, UTF-8 text, validation, sizing, and strings and arrays for public values

- **Status:** Accepted (amended by 1038)
- **Date:** 2026-12-03
- **Deciders:** NCode Group
- **Amends:** ADR-1027, its rejection of `Try…` methods and of returned arrays; ADR-1034, its rule that a caller's
  span is a destination only through `GetFixedBufferWriter()`.

## Context

[ADR-1027](1027-text-base64-hex-and-random-helpers-rent-their-output-and-return-its-owner.md)'s helpers rent their
output, and [ADR-1033](1033-binary-text-helpers-write-to-a-callers-buffer-writer.md)'s write it to a caller's buffer
writer. A consumer that checks text, sizes a buffer, fills a span it already has, reads or writes UTF-8 text, or keeps
a public value in a `string` or a `byte[]` calls `System.Buffers.Text.Base64Url`, `System.Buffers.Text.Base64` or
`Convert` itself: it sizes buffers by hand, and loses `Base64UrlStrict`'s checks or repeats them, as NCode.Identity's
`StrictBase64Url` class repeats
[ADR-1031](1031-a-strict-base64url-format-decodes-only-the-canonical-unpadded-text-jose-requires.md)'s rules.

The BCL's forms disagree (.NET 10.0.15, tested 2026-12-03 against 3 million generated strings):

- `Convert.TryFromBase64Chars`, which decodes `Base64`, accepts a last character with unused bits set, such as `+z/=`;
  `Base64.IsValid` and `Base64.DecodeFromUtf8` refuse it.
- `Base64Url.IsValid` accepts exactly what `Base64Url.DecodeFromChars` decodes, in characters and in UTF-8.
- `Base64Url.DecodeFromChars` refuses some valid padded or spaced text, such as `gA=` and `"  "`, when the destination
  is exactly the decoded length, and decodes it into a destination of `Base64Url.GetMaxDecodedLength`.

## Decision

**`BinaryTextEncoding` validates text (`IsValid`, `IsValidUtf8`), sizes buffers (`GetEncodedLength`,
`GetMaxDecodedLength`, `GetDecodedLength`), fills a caller's span (`TryEncode`, `TryDecode`, `TryEncodeUtf8`,
`TryDecodeUtf8`), writes UTF-8 text to a caller's writer (`WriteEncodedUtf8`, `WriteDecodedUtf8`), and turns a public
value into a `string` or a `byte[]` (`EncodeToString`, `DecodeToArray`), each for every `BinaryTextFormat`.**

1. The argument order is `RentEncoded`'s and `WriteEncoded`'s: the input, the format, then the destination.
2. A UTF-8 form carries a `Utf8` suffix, so its generic `ref TWriter` overload over `IBufferWriter<byte>` doesn't
   collide with `WriteEncoded<TWriter>`, and the call site says which text it handles.
3. `Try…` returns `false` only when the destination is shorter than the result, and writes nothing then. Invalid text
   throws `FormatException` with the message `RentDecoded` throws, the strict ones included, after the whole
   destination is zeroed with `CryptographicOperations.ZeroMemory`
   ([ADR-1016](1016-zeroing-and-fixed-time-comparison-call-cryptographicoperations.md)).
4. `EncodeToString` and `DecodeToArray` are for public values, such as JWK members, thumbprints, hashes and
   identifiers; their documentation says nothing zeroes their result, and a secret goes through a `Rent…`, `Write…` or
   `Try…` member.
5. `GetDecodedLength` is exact only where the length fixes the count, for `Base64UrlStrict`, `HexUpper` and `HexLower`,
   and throws `FormatException` for a length no text of the format has. `Base64` and `Base64Url` throw
   `ArgumentException`: their callers size with `GetMaxDecodedLength`, an upper bound for every format that never
   throws for a non-negative length, and use the count written.
6. Validation reads the text once, with no allocation and no exception, and accepts exactly what decoding accepts:
   `Base64` by `Convert`'s rules (` `, `\t`, `\r` and `\n` skipped, a multiple of four characters, at most two `=` and
   only at the end, unused bits ignored), `Base64Url` through `Base64Url.IsValid`, `Base64UrlStrict` through
   ADR-1031's alphabet check and `Base64Url.IsValid`, and hex as an even number of hex digits.
7. UTF-8 text decodes as the same text in characters: each byte is widened to a character in a sensitive rental,
   zeroed when it is returned, so a format accepts the same text, with the same message, in both forms. UTF-8 encoding
   writes the bytes of the text the character forms write.
8. A decoding member whose destination is shorter than `GetMaxDecodedLength` decodes into a sensitive rental of that
   length and copies the result.
9. Arguments are checked first
   ([ADR-1021](1021-a-negative-length-or-size-throws-argumentoutofrangeexception-before-anything-is-allocated.md)): a
   negative length, a byte count whose text passes `int.MaxValue` characters and an undefined format throw
   `ArgumentOutOfRangeException`, and a null writer `ArgumentNullException`, before anything is written or rented.
10. Lenient `Base64Url` text that doesn't decode throws `FormatException` with the library's message, "The text is not
    valid Base64url.", as `Base64` and hex text do, so a member reports invalid text without decoding it.
11. `Base64Url` and `Base64UrlStrict` write the same text.

## Options considered

- **A type per encoding**, such as a `StrictBase64Url` class with `IsValid` and `TryDecode`. Rejected, as in ADR-1031:
  a second vocabulary beside `BinaryTextFormat`.
- **A caller's span only through `GetFixedBufferWriter()` and a `ref` writer**
  ([ADR-1034](1034-the-public-api-takes-every-kind-of-memory-destination-ref-structs-included.md)). Rejected: the
  caller still sizes the span by hand, learns of a short span only from the writer's exception, and can't check text
  without decoding it.
- **Arrays for every value.** Rejected, as in ADR-1027: nothing zeroes them. Strings and arrays are kept to public
  values.
- **The BCL's UTF-8 decoders and `Base64.IsValid`.** Rejected: they refuse unused bits that `Convert` accepts, so
  `Base64` would accept different text in its forms.
- **Members on `BinaryTextEncoding`, one per shape, with a `Utf8` suffix for UTF-8 text** (chosen).

## Consequences

- A consumer needs no BCL Base64, Base64url or hex call, and `Base64UrlStrict`'s checks apply in every shape.
- Decoding UTF-8 text costs one sensitive rental of two bytes per byte of text.
- A `Try…` decode into a destination shorter than `GetMaxDecodedLength`, such as an exact-length one for padded
  `Base64`, costs one rental.
- `EncodeToString` and `DecodeToArray` leave their result where nothing zeroes it.
- Invalid lenient `Base64Url` text throws the library's message from every decoding member.
- The `ReadOnlySequence<byte>` forms of `WriteEncoded` throw `ArgumentOutOfRangeException` for `bytes`
  in place of the `OverflowException` they documented for a multi-segment sequence longer than `int.MaxValue` bytes.
  No such sequence could be encoded before either, so the change ships in a minor release, and the changelog names it.

## References

- [`src/NCode.Buffers/BinaryTextEncoding.cs`](../../src/NCode.Buffers/BinaryTextEncoding.cs)
- [ADR-1016](1016-zeroing-and-fixed-time-comparison-call-cryptographicoperations.md),
  [ADR-1021](1021-a-negative-length-or-size-throws-argumentoutofrangeexception-before-anything-is-allocated.md),
  [ADR-1027](1027-text-base64-hex-and-random-helpers-rent-their-output-and-return-its-owner.md),
  [ADR-1031](1031-a-strict-base64url-format-decodes-only-the-canonical-unpadded-text-jose-requires.md),
  [ADR-1033](1033-binary-text-helpers-write-to-a-callers-buffer-writer.md),
  [ADR-1034](1034-the-public-api-takes-every-kind-of-memory-destination-ref-structs-included.md)
- https://github.com/NCodeGroup/Buffers/issues/144
