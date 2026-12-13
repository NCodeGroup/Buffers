// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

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
            (
                "The secure encodings decode strictly and rent their output",
                SecureEncodingsAreStrict
            ),
            ("A string splits into segments without copies", StringSplitsIntoSegments),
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
}
