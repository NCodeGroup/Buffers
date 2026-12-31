// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using JetBrains.Annotations;

namespace NCode.Buffers;

/// <summary>
/// Specifies a text representation of binary data.
/// </summary>
/// <seealso href="/guides/encode-a-secret/"/>
[PublicAPI]
public enum BinaryTextFormat
{
    /// <summary>
    /// Standard Base64 text, which uses the <c>+</c> and <c>/</c> characters and <c>=</c> padding.
    /// </summary>
    Base64 = 0,

    /// <summary>
    /// URL-safe Base64 text, which uses the <c>-</c> and <c>_</c> characters. Encoding writes no padding; decoding also
    /// accepts <c>=</c> padding and whitespace. Use <see cref="Base64UrlStrict"/> to refuse them.
    /// </summary>
    Base64Url = 1,

    /// <summary>
    /// Hexadecimal text. Encoding writes the uppercase digits <c>A</c> through <c>F</c>.
    /// Decoding accepts digits in either case, as it does for <see cref="HexLower"/>.
    /// </summary>
    HexUpper = 2,

    /// <summary>
    /// Hexadecimal text. Encoding writes the lowercase digits <c>a</c> through <c>f</c>.
    /// Decoding accepts digits in either case, as it does for <see cref="HexUpper"/>.
    /// </summary>
    HexLower = 3,

    /// <summary>
    /// Canonical unpadded URL-safe Base64 text, as JOSE requires (RFC 7515 section 2): decoding accepts only the
    /// characters <c>A</c>-<c>Z</c>, <c>a</c>-<c>z</c>, <c>0</c>-<c>9</c>, <c>-</c> and <c>_</c>, and refuses <c>=</c>
    /// padding, whitespace, a length that leaves one character over and a final character whose unused bits are not
    /// zero. Encoding writes the same text as <see cref="Base64Url"/>.
    /// </summary>
    Base64UrlStrict = 4,

    /// <summary>
    /// Base32 text without padding, in the alphabet of RFC 4648 section 6, the form in which an authenticator app reads
    /// a TOTP secret. Encoding writes the uppercase letters <c>A</c>-<c>Z</c> and the digits <c>2</c>-<c>7</c>.
    /// Decoding accepts the letters in either case, and refuses <c>=</c> padding, whitespace, any other character, a
    /// length that leaves one, three or six characters over a whole group of eight, and a final character whose unused
    /// bits are not zero.
    /// </summary>
    Base32 = 5,
}
