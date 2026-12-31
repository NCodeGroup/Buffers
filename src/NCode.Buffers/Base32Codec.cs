// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Numerics;

namespace NCode.Buffers;

/// <summary>
/// Encodes, decodes and validates Base32 text without padding, in the alphabet of RFC 4648 section 6, as characters
/// or as UTF-8 bytes.
/// </summary>
/// <remarks>
/// Encoding writes the uppercase letters <c>A</c>-<c>Z</c> and the digits <c>2</c>-<c>7</c>. Decoding accepts the
/// letters in either case, and refuses padding, whitespace, any other character, a length that leaves one, three or
/// six characters over a whole group of eight, and a last character whose unused bits are not zero.
/// </remarks>
internal static class Base32Codec
{
    /// <summary>
    /// The largest byte count whose Base32 text fits in <see cref="int.MaxValue"/> characters.
    /// </summary>
    internal const int MaxByteCount = 1_342_177_279;

    /// <summary>
    /// The characters encoding writes, in the order of the 5-bit values they stand for.
    /// </summary>
    private const string Alphabet = "ABCDEFGHIJKLMNOPQRSTUVWXYZ234567";

    /// <summary>
    /// Gets the number of characters that bytes of the given count encode to.
    /// </summary>
    /// <param name="byteCount">
    /// The number of bytes to encode, from 0 through <see cref="MaxByteCount"/>.
    /// </param>
    /// <returns>The number of characters of the text, one for every 5 bits rounded up.</returns>
    internal static int GetEncodedLength(int byteCount) => (int)(((long)byteCount * 8 + 4) / 5);

    /// <summary>
    /// Gets the number of bytes that text of the given length decodes to, when the length is one a text can have.
    /// </summary>
    /// <param name="textLength">The number of characters in the text, which is not negative.</param>
    /// <returns>The number of whole bytes in the 5 bits of each character.</returns>
    internal static int GetMaxDecodedLength(int textLength) => (int)((long)textLength * 5 / 8);

    /// <summary>
    /// Determines whether text of the given length can be valid, which it is unless it leaves one, three or six
    /// characters over a whole group of eight.
    /// </summary>
    /// <param name="textLength">The number of characters in the text, which is not negative.</param>
    /// <returns><see langword="true"/> when a text of that length can be valid; otherwise, <see langword="false"/>.</returns>
    internal static bool IsValidLength(int textLength) => (textLength % 8) is not (1 or 3 or 6);

    /// <summary>
    /// Determines whether the text is valid Base32, and how many bytes it decodes to.
    /// </summary>
    /// <typeparam name="T">The type of an element of the text, which is <see cref="char"/> or <see cref="byte"/>.</typeparam>
    /// <param name="text">The text to check.</param>
    /// <param name="decodedLength">The number of bytes the text decodes to when it is valid; otherwise, 0.</param>
    /// <returns><see langword="true"/> when the text is valid Base32; otherwise, <see langword="false"/>.</returns>
    internal static bool IsValid<T>(ReadOnlySpan<T> text, out int decodedLength)
        where T : unmanaged, IBinaryInteger<T>
    {
        decodedLength = 0;
        if (!IsValidLength(text.Length))
            return false;

        var value = 0;
        foreach (var element in text)
        {
            var character = int.CreateTruncating(element);
            value = GetValue(character);
            if (value < 0)
                return false;
        }

        var unusedBits = text.Length % 8 * 5 % 8;
        var unusedMask = (1 << unusedBits) - 1;
        if ((value & unusedMask) != 0)
            return false;

        decodedLength = GetMaxDecodedLength(text.Length);
        return true;
    }

    /// <summary>
    /// Decodes the text into <paramref name="destination"/>, when the text is valid Base32 and the destination is
    /// long enough.
    /// </summary>
    /// <param name="text">The text to decode.</param>
    /// <param name="destination">The span that receives the decoded bytes.</param>
    /// <param name="bytesWritten">The number of bytes written, or 0 when the method returns <see langword="false"/>.</param>
    /// <returns>
    /// <see langword="true"/> when the text is valid and its bytes fit in <paramref name="destination"/>; otherwise,
    /// <see langword="false"/>, and <paramref name="destination"/> is left as it was.
    /// </returns>
    internal static bool TryDecode(
        ReadOnlySpan<char> text,
        Span<byte> destination,
        out int bytesWritten
    )
    {
        if (!IsValid(text, out var length) || destination.Length < length)
        {
            bytesWritten = 0;
            return false;
        }

        var buffer = 0;
        var bits = 0;
        var index = 0;
        foreach (var character in text)
        {
            buffer = ((buffer << 5) | GetValue(character)) & 0xFFF;
            bits += 5;
            if (bits < 8)
                continue;

            bits -= 8;
            destination[index++] = (byte)(buffer >> bits);
        }

        bytesWritten = index;
        return true;
    }

    /// <summary>
    /// Encodes the bytes into <paramref name="destination"/>, which is at least as long as
    /// <see cref="GetEncodedLength"/> gives for them.
    /// </summary>
    /// <typeparam name="T">The type of an element of the text, which is <see cref="char"/> or <see cref="byte"/>.</typeparam>
    /// <param name="bytes">The bytes to encode.</param>
    /// <param name="destination">The span that receives the text.</param>
    /// <returns>The number of elements written to <paramref name="destination"/>.</returns>
    internal static int Encode<T>(ReadOnlySpan<byte> bytes, Span<T> destination)
        where T : unmanaged, IBinaryInteger<T>
    {
        var buffer = 0;
        var bits = 0;
        var index = 0;
        foreach (var value in bytes)
        {
            buffer = ((buffer << 8) | value) & 0x1FFF;
            bits += 8;
            while (bits >= 5)
            {
                bits -= 5;
                destination[index++] = T.CreateTruncating(Alphabet[(buffer >> bits) & 31]);
            }
        }

        if (bits > 0)
            destination[index++] = T.CreateTruncating(Alphabet[(buffer << (5 - bits)) & 31]);

        return index;
    }

    /// <summary>
    /// Gets the 5-bit value a character stands for.
    /// </summary>
    /// <param name="character">The character, as its code.</param>
    /// <returns>The value from 0 through 31, or -1 when the character is outside the alphabet.</returns>
    private static int GetValue(int character) =>
        character switch
        {
            >= 'A' and <= 'Z' => character - 'A',
            >= 'a' and <= 'z' => character - 'a',
            >= '2' and <= '7' => character - '2' + 26,
            _ => -1,
        };
}
