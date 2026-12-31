<!-- template:package-header -->
# NCode.Buffers

[![CI](https://github.com/NCodeGroup/Buffers/actions/workflows/ci.yml/badge.svg?branch=main)](https://github.com/NCodeGroup/Buffers/actions/workflows/ci.yml?query=branch%3Amain) [![Target framework](https://img.shields.io/badge/dynamic/xml?url=https%3A%2F%2Fraw.githubusercontent.com%2FNCodeGroup%2FBuffers%2Fmain%2Fsrc%2FNCode.Buffers%2FNCode.Buffers.csproj&query=%2F%2FTargetFramework%20%7C%20%2F%2FTargetFrameworks&label=target&logo=dotnet&color=512BD4)](https://www.nuget.org/packages/NCode.Buffers#supportedframeworks-body-tab) [![Documentation](https://img.shields.io/badge/docs-buffers.ncode.io-512BD4)](https://buffers.ncode.io/) [![License](https://img.shields.io/github/license/NCodeGroup/Buffers)](https://github.com/NCodeGroup/Buffers/blob/main/LICENSE.txt)
<!-- /template:package-header -->

[![Coverage](https://codecov.io/gh/NCodeGroup/Buffers/branch/main/graph/badge.svg)](https://codecov.io/gh/NCodeGroup/Buffers)

Pinned, pooled .NET buffers that zero themselves on dispose, for keys and other secrets, plus fixed-size buffer writers and string splitting without substring copies.

The [documentation site](https://buffers.ncode.io/) has a quick start, a guide for each task, the concepts behind the buffers, the evidence for each guarantee and a reference for every public member.

## Installation

```shell
dotnet add package NCode.Buffers
```

The target frameworks are the ones the package's `.csproj` declares; they are listed on [nuget.org's Frameworks tab](https://www.nuget.org/packages/NCode.Buffers#supportedframeworks-body-tab) and shown by the badge above. [CHANGELOG.md](https://github.com/NCodeGroup/Buffers/blob/main/CHANGELOG.md) records when a framework is added or dropped and which release line to stay on. The package depends on Nerdbank.Streams, whose `Sequence<T>` the pooled buffer writers return.

The package is trim and native AOT compatible: its assembly is marked trimmable and AOT compatible, the trim and AOT analyzers run on every build, and CI publishes [a smoke application](https://github.com/NCodeGroup/Buffers/blob/main/tests/NCode.Buffers.AotSmoke/Smoke.cs) with `PublishAot` and runs the native binary ([ADR-1037](https://github.com/NCodeGroup/Buffers/blob/main/docs/decisions/1037-the-package-is-trim-and-native-aot-compatible-checked-by-a-published-smoke-application.md)).

## Example

This example derives a key from a password, verifies an HMAC-SHA256 signature with it, and zeroes the derived key and the expected MAC when the method returns.

<!-- snippet: QuickStart -->
```cs
using System.Security.Cryptography;
using NCode.Buffers;

public static class Signatures
{
    public static bool VerifySignature(
        ReadOnlySpan<byte> password,
        ReadOnlySpan<byte> salt,
        ReadOnlySpan<byte> payload,
        ReadOnlySpan<byte> signature
    )
    {
        // A pinned, pooled 32-byte key, zeroed when keyOwner is disposed.
        using var keyOwner = BufferFactory.Rent(32, isSensitive: true, out Span<byte> key);
        Rfc2898DeriveBytes.Pbkdf2(
            password,
            salt,
            key,
            iterations: 600_000,
            HashAlgorithmName.SHA256
        );

        // The expected MAC lives on the stack and is zeroed when expectedLifetime is disposed.
        Span<byte> expected = stackalloc byte[HMACSHA256.HashSizeInBytes];
        using var expectedLifetime = expected.GetSecureLifetime();
        HMACSHA256.HashData(key, payload, expected);

        // Constant time, so the comparison doesn't reveal where the MACs differ.
        return CryptographicOperations.FixedTimeEquals(expected, signature);
    }
}
```
<!-- endSnippet -->

## Binary text

`BinaryTextEncoding` converts between bytes and Base64, Base64url, upper or lower case hex or Base32 text, in every `BinaryTextFormat`. `RentEncoded` and `RentDecoded` rent the result, `WriteEncoded` and `WriteDecoded` and their `Utf8` forms write to a caller's buffer writer, `TryEncode` and `TryDecode` and their `Utf8` forms work in a caller's span, `IsValid` and `IsValidUtf8` check text, `GetEncodedLength`, `GetMaxDecodedLength` and `GetDecodedLength` size buffers, and `EncodeToString` and `DecodeToArray` turn a public value into a `string` or a `byte[]`, which nothing zeroes. Decode base64url with `Base64UrlStrict`, which refuses text the strict rules reject. Both hexadecimal formats decode digits in either case; `HexUpper` and `HexLower` differ only in the case they encode. `Base32` writes the unpadded RFC 4648 text an authenticator app reads as a TOTP secret, and decodes its letters in either case.

`IsValid` checks text without decoding it or throwing. `GetEncodedLength`, `GetMaxDecodedLength` and `GetDecodedLength` size a buffer: the last is exact for `Base64UrlStrict`, hex and `Base32`, whose length fixes the count, and throws for `Base64` and `Base64Url`, which are sized with `GetMaxDecodedLength` and the count written. `TryEncode` and `TryDecode` fill a span you pass and return `false` only when it is too short, writing nothing then; invalid text throws `FormatException` with the span zeroed.

<!-- snippet: CheckAndDecodeBinaryText -->
```cs
// Check strict Base64url text, then decode it into a stack buffer that is zeroed on dispose.
const string text = "-_8B";
var isValid = BinaryTextEncoding.IsValid(text, BinaryTextFormat.Base64UrlStrict);
var length = BinaryTextEncoding.GetDecodedLength(
    text.Length,
    BinaryTextFormat.Base64UrlStrict
);
Span<byte> key = stackalloc byte[length];
using var keyLifetime = key.GetSecureLifetime();
var isDecoded = BinaryTextEncoding.TryDecode(
    text,
    BinaryTextFormat.Base64UrlStrict,
    key,
    out var count
);
```
<!-- endSnippet -->

`IsValidUtf8`, `TryEncodeUtf8`, `TryDecodeUtf8`, `WriteEncodedUtf8` and `WriteDecodedUtf8` do the same for UTF-8 text, such as a JSON value's bytes, and accept and write exactly the text the character forms do.

<!-- snippet: Utf8BinaryText -->
```cs
// Decode UTF-8 text into a sensitive writer, and encode a hash as UTF-8 hex.
using var keyWriter = BufferFactory.CreatePooledBufferWriter(isSensitive: true);
var keyLength = BinaryTextEncoding.WriteDecodedUtf8(
    "-_8B"u8,
    BinaryTextFormat.Base64UrlStrict,
    keyWriter
);
var hash = SHA256.HashData("data"u8);
Span<byte> hex = stackalloc byte[64];
var isEncoded = BinaryTextEncoding.TryEncodeUtf8(
    hash,
    BinaryTextFormat.HexLower,
    hex,
    out var hexLength
);
```
<!-- endSnippet -->

`EncodeToString` and `DecodeToArray` return a `string` or a `byte[]`, which nothing zeroes, for public values such as a thumbprint, a hash or an identifier.

<!-- snippet: PublicBinaryText -->
```cs
// A hash is public: keep its text as a string, and its bytes as an array.
var hash = SHA256.HashData("data"u8);
var thumbprint = BinaryTextEncoding.EncodeToString(hash, BinaryTextFormat.Base64UrlStrict);
byte[] decodedHash = BinaryTextEncoding.DecodeToArray(
    thumbprint,
    BinaryTextFormat.Base64UrlStrict
);
```
<!-- endSnippet -->

## Learn more

- [Documentation site](https://buffers.ncode.io/)
- [README and samples](https://github.com/NCodeGroup/Buffers#readme)
- [Choosing a type](https://github.com/NCodeGroup/Buffers#choosing-a-type)
- [Security notes](https://github.com/NCodeGroup/Buffers#security-notes)
- [Changelog](https://github.com/NCodeGroup/Buffers/blob/main/CHANGELOG.md)
- [Report a vulnerability](https://github.com/NCodeGroup/Buffers/blob/main/SECURITY.md)
