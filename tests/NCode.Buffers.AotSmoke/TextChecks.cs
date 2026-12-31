// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Security.Cryptography;
using System.Text;

namespace NCode.Buffers.AotSmoke;

/// <summary>
/// Checks the text helpers.
/// </summary>
internal static class TextChecks
{
    public static (string Name, Action Run)[] All =>
        [
            ("Every binary text format round-trips", FormatsRoundTrip),
            ("The strict base64url format rejects padding", StrictFormatRejectsPadding),
            ("The base32 format writes unpadded RFC 4648 text", Base32WritesRfc4648Text),
            (
                "The secure encodings decode strictly and rent their output",
                SecureEncodingsAreStrict
            ),
            ("A string splits into segments without copies", StringSplitsIntoSegments),
            ("Random bytes become text in one call", RandomBytesBecomeText),
            ("Random bytes become text in a span", RandomBytesBecomeTextInSpan),
            ("A value is framed with its big-endian length", ValueIsFramed),
        ];

    private static void FormatsRoundTrip()
    {
        byte[] bytes = [1, 2, 3, 250, 251, 252];

        foreach (var format in Enum.GetValues<BinaryTextFormat>())
        {
            var text = BinaryTextEncoding.EncodeToString(bytes, format);
            var decoded = BinaryTextEncoding.DecodeToArray(text, format);
            var roundTrips = decoded.AsSpan().SequenceEqual(bytes);

            Check.Expect(roundTrips, $"{format} does not round-trip");
        }
    }

    private static void StrictFormatRejectsPadding()
    {
        var acceptsCanonical = BinaryTextEncoding.IsValid("AQID", BinaryTextFormat.Base64UrlStrict);
        var acceptsPadded = BinaryTextEncoding.IsValid("AQI=", BinaryTextFormat.Base64UrlStrict);

        Check.Expect(acceptsCanonical, "canonical text is invalid");
        Check.Expect(!acceptsPadded, "padded text is valid");
    }

    private static void Base32WritesRfc4648Text()
    {
        var text = BinaryTextEncoding.EncodeToString("foobar"u8, BinaryTextFormat.Base32);
        var acceptsLowercase = BinaryTextEncoding.IsValid("mzxw6ytboi", BinaryTextFormat.Base32);
        var acceptsPadded = BinaryTextEncoding.IsValid("MZXW6YQ=", BinaryTextFormat.Base32);

        Check.Expect(text == "MZXW6YTBOI", "the text is not the RFC 4648 text");
        Check.Expect(acceptsLowercase, "lowercase text is invalid");
        Check.Expect(!acceptsPadded, "padded text is valid");
    }

    private static void SecureEncodingsAreStrict()
    {
        using var owner = SecureEncoding.UTF8.RentBytes(
            "héllo",
            isSensitive: true,
            out Span<byte> bytes
        );

        var decoded = SecureEncoding.UTF8.GetString(bytes);

        Check.Expect(decoded == "héllo", "the rented bytes do not decode to the text");
        Check.Throws<DecoderFallbackException>(
            () => SecureEncoding.UTF8.GetString([0xC3]),
            "invalid UTF-8 decoded"
        );
    }

    private static void StringSplitsIntoSegments()
    {
        var segments = "a,bc,,d".SplitSegments(',');
        var length = 0;

        foreach (var segment in segments)
            length += segment.Memory.Length;

        Check.Expect(segments.Count == 4, "the string did not split into four segments");
        Check.Expect(length == 4, "the segments do not hold the text between the separators");
    }

    private static void RandomBytesBecomeText()
    {
        var nonce = BinaryTextEncoding.CreateRandomString(16, BinaryTextFormat.HexLower);
        using var token = BinaryTextEncoding.CreateRandomSecret(32, BinaryTextFormat.Base64Url);
        var tokenText = token.Reveal();

        var isNonceValid = BinaryTextEncoding.IsValid(nonce, BinaryTextFormat.HexLower);
        var isTokenValid = BinaryTextEncoding.IsValid(tokenText, BinaryTextFormat.Base64Url);

        Check.Expect(nonce.Length == 32, "the random string is not the text of 16 bytes");
        Check.Expect(isNonceValid, "the random string is not hex");
        Check.Expect(tokenText.Length == 43, "the random secret is not the text of 32 bytes");
        Check.Expect(isTokenValid, "the random secret is not base64url");
    }

    private static void RandomBytesBecomeTextInSpan()
    {
        Span<char> text = stackalloc char[32];
        Span<byte> utf8 = stackalloc byte[43];

        var isTextWritten = BinaryTextEncoding.TryCreateRandom(
            16,
            BinaryTextFormat.HexUpper,
            text,
            out var charsWritten
        );
        var isUtf8Written = BinaryTextEncoding.TryCreateRandomUtf8(
            32,
            BinaryTextFormat.Base64Url,
            utf8,
            out var bytesWritten
        );
        var isTextValid = BinaryTextEncoding.IsValid(text, BinaryTextFormat.HexUpper);
        var isUtf8Valid = BinaryTextEncoding.IsValidUtf8(utf8, BinaryTextFormat.Base64Url);

        Check.Expect(isTextWritten && charsWritten == 32, "the random text is not 32 characters");
        Check.Expect(isTextValid, "the random text is not upper-case hex");
        Check.Expect(isUtf8Written && bytesWritten == 43, "the random UTF-8 text is not 43 bytes");
        Check.Expect(isUtf8Valid, "the random UTF-8 text is not base64url");
    }

    private static void ValueIsFramed()
    {
        Span<byte> storage = stackalloc byte[16];
        var writer = storage.GetFixedBufferWriter();
        var count = LengthPrefixed.Write("A256GCM", ref writer);

        using var fromText = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        LengthPrefixed.AppendData(fromText, "A256GCM");
        var textDigest = fromText.GetHashAndReset();
        var frameDigest = SHA256.HashData(writer.WrittenSpan);

        var isFramed = writer.WrittenSpan.SequenceEqual("\0\0\0\u0007A256GCM"u8);
        var isSameDigest = textDigest.AsSpan().SequenceEqual(frameDigest);

        Check.Expect(count == 11, "the frame is not 11 bytes");
        Check.Expect(isFramed, "the frame is not the big-endian length and the UTF-8 bytes");
        Check.Expect(isSameDigest, "the hash did not take the frame");
    }
}
