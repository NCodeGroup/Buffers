# 1038. A Base32 format writes the unpadded RFC 4648 text an authenticator app reads

- **Status:** Accepted
- **Date:** 2026-12-31
- **Deciders:** NCode Group
- **Amends:** [ADR-1035](1035-binary-text-helpers-cover-spans-utf-8-validation-sizing-and-public-strings-and-arrays.md),
  items 5 and 6, whose lists of exact-length and validated formats gain `Base32`.

## Context

An authenticator app enrolls a TOTP secret (RFC 6238) from an `otpauth://` key URI or the text a person types, and
reads the secret as Base32 without padding, in the alphabet of RFC 4648 section 6: the letters `A`–`Z` and the digits
`2`–`7`. RFC 4648 section 6 says the encoding is designed for text that must be case-insensitive. NCode.Identity takes
every binary text format from NCode.Buffers (NCodeGroup/Identity ADR-1190) and enrolls an authenticator with this one
(NCodeGroup/Identity ADR-1567), so the format belongs here, beside its encoder, decoder and validator. .NET has no
Base32 encoder.

## Decision

**`BinaryTextFormat.Base32` is unpadded RFC 4648 Base32: encoding writes the uppercase alphabet with no `=`, and
decoding accepts the letters in either case and refuses `=` padding, whitespace, any other character, a length that
leaves one, three or six characters over a whole group of eight, and a final character whose unused bits are not zero,
with `FormatException`.**

- The value is appended to the enum as `5`; no existing value is renumbered.
- Every `BinaryTextEncoding` member takes it, as it takes every other format
  ([ADR-1035](1035-binary-text-helpers-cover-spans-utf-8-validation-sizing-and-public-strings-and-arrays.md)): renting,
  writing to a buffer writer, filling a span, UTF-8 text, validation, sizing, and strings and arrays for public values.
- `GetDecodedLength` gives its exact byte count, since a valid text's length fixes it.
- An internal codec, written for this library, encodes, decodes and validates it, and validates the whole text before it
  writes a byte.

## Options considered

- Decode only uppercase, as `Base64UrlStrict` decodes one spelling
  ([ADR-1031](1031-a-strict-base64url-format-decodes-only-the-canonical-unpadded-text-jose-requires.md)). Rejected:
  RFC 4648 designs Base32 for case-insensitive text, a person types a secret in either case, and the hexadecimal
  formats already decode both.
- Accept padding and whitespace, as `Base64Url` does. Rejected: a TOTP secret has no padding, and accepting it gives one
  secret several spellings with no reader that needs them.
- A `Base32` class with methods of its own. Rejected: it is a second shape beside the `BinaryTextFormat` vocabulary
  every helper takes.
- Crockford's Base32, which NCode.Identity's recovery codes use. Rejected for this value: it is another alphabet with
  other decoding rules, and an authenticator app reads RFC 4648.

## Consequences

- NCode.Identity encodes a TOTP secret with `BinaryTextFormat.Base32` and needs no encoder of its own.
- A lowercase text decodes to the same bytes as its uppercase text, so a caller that compares the text itself, not its
  bytes, folds its case first.
- Crockford's Base32 stays outside this format; a reader that needs it asks for a format of its own.

## References

- [`src/NCode.Buffers/BinaryTextFormat.cs`](../../src/NCode.Buffers/BinaryTextFormat.cs)
- [`src/NCode.Buffers/Base32Codec.cs`](../../src/NCode.Buffers/Base32Codec.cs)
- [ADR-1031](1031-a-strict-base64url-format-decodes-only-the-canonical-unpadded-text-jose-requires.md): a strict
  Base64url format decodes only the canonical unpadded text JOSE requires.
- [ADR-1035](1035-binary-text-helpers-cover-spans-utf-8-validation-sizing-and-public-strings-and-arrays.md): binary text
  helpers cover spans, UTF-8 text, validation, sizing, and strings and arrays for public values.
- RFC 4648 section 6: <https://www.rfc-editor.org/rfc/rfc4648#section-6>
- RFC 6238: <https://www.rfc-editor.org/rfc/rfc6238>
- Issue: <https://github.com/NCodeGroup/Buffers/issues/238>
