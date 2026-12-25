// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Buffers;
using System.Buffers.Binary;
using System.Security.Cryptography;
using JetBrains.Annotations;

namespace NCode.Buffers;

/// <summary>
/// Frames a value as a four-byte big-endian length followed by its bytes, so that several values written or hashed
/// one after another can't be read in more than one way.
/// </summary>
/// <remarks>
/// <para>
/// A string is framed as its UTF-8 bytes, encoded by <see cref="SecureEncoding.UTF8"/>, which throws on text that
/// isn't valid UTF-16, such as a lone surrogate. A string and its UTF-8 bytes frame to the same bytes.
/// </para>
/// <para>
/// The length is the number of bytes that follow it, as a 32-bit signed integer in big-endian order, the framing the
/// Concat KDF of RFC 7518 section 4.6.2 uses. An empty value frames to the four bytes of a zero length.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// using var writer = BufferFactory.CreateContiguousBufferWriter(isSensitive: false);
/// LengthPrefixed.Write("A256GCM", writer);
/// LengthPrefixed.Write(ReadOnlySpan&lt;byte&gt;.Empty, writer);
/// // writer.WrittenSpan holds 0, 0, 0, 7, "A256GCM", then 0, 0, 0, 0.
/// </code>
/// </example>
/// <seealso href="/guides/fixed-size-buffer/"/>
[PublicAPI]
public static class LengthPrefixed
{
    /// <summary>
    /// The number of bytes of the length that comes before each value.
    /// </summary>
    private const int PrefixLength = sizeof(int);

    /// <summary>
    /// Gets the number of bytes a string frames to: four for its length, then its UTF-8 bytes.
    /// </summary>
    /// <param name="value">The string to frame.</param>
    /// <returns>The number of bytes <see cref="Write(ReadOnlySpan{char}, IBufferWriter{byte})"/> writes.</returns>
    /// <exception cref="ArgumentException">Thrown when <paramref name="value"/> isn't valid UTF-16.</exception>
    /// <exception cref="OverflowException">Thrown when the framed value is longer than <see cref="int.MaxValue"/> bytes.</exception>
    /// <example>
    /// <code>
    /// var byteCount = LengthPrefixed.GetByteCount("A256GCM"); // 11
    /// </code>
    /// </example>
    public static int GetByteCount(ReadOnlySpan<char> value) =>
        checked(PrefixLength + SecureEncoding.UTF8.GetByteCount(value));

    /// <summary>
    /// Gets the number of bytes a byte span frames to: four for its length, then its bytes.
    /// </summary>
    /// <param name="value">The bytes to frame.</param>
    /// <returns>The number of bytes <see cref="Write(ReadOnlySpan{byte}, IBufferWriter{byte})"/> writes.</returns>
    /// <exception cref="OverflowException">Thrown when the framed value is longer than <see cref="int.MaxValue"/> bytes.</exception>
    /// <example>
    /// <code>
    /// byte[] partyInfo = [1, 2, 3];
    /// var byteCount = LengthPrefixed.GetByteCount(partyInfo); // 7
    /// </code>
    /// </example>
    public static int GetByteCount(ReadOnlySpan<byte> value) =>
        checked(PrefixLength + value.Length);

    /// <summary>
    /// Writes a string to the writer as its four-byte big-endian UTF-8 length, then its UTF-8 bytes.
    /// </summary>
    /// <param name="value">The string to frame.</param>
    /// <param name="writer">The writer that receives the framed bytes.</param>
    /// <returns>The number of bytes written to <paramref name="writer"/>, which it is advanced by.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="writer"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="value"/> isn't valid UTF-16. The writer is not advanced.
    /// </exception>
    /// <exception cref="OverflowException">Thrown when the framed value is longer than <see cref="int.MaxValue"/> bytes.</exception>
    /// <remarks>
    /// The writer is asked once for a span of <see cref="GetByteCount(ReadOnlySpan{char})"/> bytes, and advanced once.
    /// </remarks>
    /// <example>
    /// <code>
    /// using var writer = BufferFactory.CreateContiguousBufferWriter(isSensitive: false);
    /// var count = LengthPrefixed.Write("A256GCM", writer); // 11
    /// </code>
    /// </example>
    public static int Write(ReadOnlySpan<char> value, IBufferWriter<byte> writer) =>
        Write(value, ref writer);

    /// <summary>
    /// Writes a string to the writer as its four-byte big-endian UTF-8 length, then its UTF-8 bytes.
    /// </summary>
    /// <typeparam name="TWriter">
    /// The type of the writer, which may be a ref struct such as <see cref="FixedSpanBufferWriter{T}"/>
    /// or a mutable struct.
    /// </typeparam>
    /// <param name="value">The string to frame.</param>
    /// <param name="writer">
    /// The writer that receives the framed bytes, passed by reference so a struct writer keeps its position.
    /// </param>
    /// <returns>The number of bytes written to <paramref name="writer"/>, which it is advanced by.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="writer"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="value"/> isn't valid UTF-16. The writer is not advanced.
    /// </exception>
    /// <exception cref="OverflowException">Thrown when the framed value is longer than <see cref="int.MaxValue"/> bytes.</exception>
    /// <remarks>
    /// The writer is asked once for a span of <see cref="GetByteCount(ReadOnlySpan{char})"/> bytes, and advanced once.
    /// A writer that can't hand out a span that long, such as a <see cref="FixedSpanBufferWriter{T}"/> with too little
    /// free capacity, throws its own exception before anything is written.
    /// </remarks>
    /// <example>
    /// <code>
    /// Span&lt;byte&gt; buffer = stackalloc byte[LengthPrefixed.GetByteCount("A256GCM")];
    /// var writer = buffer.GetFixedBufferWriter();
    /// var count = LengthPrefixed.Write("A256GCM", ref writer); // 11
    /// </code>
    /// </example>
    public static int Write<TWriter>(ReadOnlySpan<char> value, ref TWriter writer)
        where TWriter : IBufferWriter<byte>, allows ref struct
    {
        if (writer is null)
        {
            throw new ArgumentNullException(nameof(writer));
        }

        var total = GetByteCount(value);
        var span = writer.GetSpan(total);
        BinaryPrimitives.WriteInt32BigEndian(span, total - PrefixLength);
        SecureEncoding.UTF8.GetBytes(value, span[PrefixLength..total]);
        writer.Advance(total);
        return total;
    }

    /// <summary>
    /// Writes bytes to the writer as their four-byte big-endian length, then the bytes.
    /// </summary>
    /// <param name="value">The bytes to frame.</param>
    /// <param name="writer">The writer that receives the framed bytes.</param>
    /// <returns>The number of bytes written to <paramref name="writer"/>, which it is advanced by.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="writer"/> is <see langword="null"/>.</exception>
    /// <exception cref="OverflowException">Thrown when the framed value is longer than <see cref="int.MaxValue"/> bytes.</exception>
    /// <remarks>
    /// The writer is asked once for a span of <see cref="GetByteCount(ReadOnlySpan{byte})"/> bytes, and advanced once.
    /// </remarks>
    /// <example>
    /// <code>
    /// byte[] partyInfo = [1, 2, 3];
    /// using var writer = BufferFactory.CreateContiguousBufferWriter(isSensitive: false);
    /// var count = LengthPrefixed.Write(partyInfo, writer); // 7
    /// </code>
    /// </example>
    public static int Write(ReadOnlySpan<byte> value, IBufferWriter<byte> writer) =>
        Write(value, ref writer);

    /// <summary>
    /// Writes bytes to the writer as their four-byte big-endian length, then the bytes.
    /// </summary>
    /// <typeparam name="TWriter">
    /// The type of the writer, which may be a ref struct such as <see cref="FixedSpanBufferWriter{T}"/>
    /// or a mutable struct.
    /// </typeparam>
    /// <param name="value">The bytes to frame.</param>
    /// <param name="writer">
    /// The writer that receives the framed bytes, passed by reference so a struct writer keeps its position.
    /// </param>
    /// <returns>The number of bytes written to <paramref name="writer"/>, which it is advanced by.</returns>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="writer"/> is <see langword="null"/>.</exception>
    /// <exception cref="OverflowException">Thrown when the framed value is longer than <see cref="int.MaxValue"/> bytes.</exception>
    /// <remarks>
    /// The writer is asked once for a span of <see cref="GetByteCount(ReadOnlySpan{byte})"/> bytes, and advanced once.
    /// A writer that can't hand out a span that long, such as a <see cref="FixedSpanBufferWriter{T}"/> with too little
    /// free capacity, throws its own exception before anything is written.
    /// </remarks>
    /// <example>
    /// <code>
    /// byte[] partyInfo = [1, 2, 3];
    /// Span&lt;byte&gt; buffer = stackalloc byte[LengthPrefixed.GetByteCount(partyInfo)];
    /// var writer = buffer.GetFixedBufferWriter();
    /// var count = LengthPrefixed.Write(partyInfo, ref writer); // 7
    /// </code>
    /// </example>
    public static int Write<TWriter>(ReadOnlySpan<byte> value, ref TWriter writer)
        where TWriter : IBufferWriter<byte>, allows ref struct
    {
        if (writer is null)
        {
            throw new ArgumentNullException(nameof(writer));
        }

        var total = GetByteCount(value);
        var span = writer.GetSpan(total);
        BinaryPrimitives.WriteInt32BigEndian(span, value.Length);
        value.CopyTo(span[PrefixLength..]);
        writer.Advance(total);
        return total;
    }

    /// <summary>
    /// Appends a string to the hash as its four-byte big-endian UTF-8 length, then its UTF-8 bytes.
    /// </summary>
    /// <param name="hash">The hash to append to.</param>
    /// <param name="value">The string to frame.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="hash"/> is <see langword="null"/>.</exception>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="value"/> isn't valid UTF-16. Nothing is appended.
    /// </exception>
    /// <exception cref="OverflowException">Thrown when the framed value is longer than <see cref="int.MaxValue"/> bytes.</exception>
    /// <remarks>
    /// The UTF-8 bytes are encoded into a buffer rented with <c>isSensitive: true</c>, which is zeroed before the
    /// method returns or throws, so the string's bytes are left nowhere but in the hash's state.
    /// </remarks>
    /// <example>
    /// <code>
    /// using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
    /// LengthPrefixed.AppendData(hash, "tenant");
    /// LengthPrefixed.AppendData(hash, "key");
    /// byte[] digest = hash.GetHashAndReset();
    /// </code>
    /// </example>
    public static void AppendData(IncrementalHash hash, ReadOnlySpan<char> value)
    {
        ArgumentNullException.ThrowIfNull(hash);

        var total = GetByteCount(value);
        using var owner = BufferFactory.Rent(total, isSensitive: true, out Span<byte> buffer);
        var writer = buffer.GetFixedBufferWriter();
        Write(value, ref writer);
        hash.AppendData(writer.WrittenSpan);
    }

    /// <summary>
    /// Appends bytes to the hash as their four-byte big-endian length, then the bytes.
    /// </summary>
    /// <param name="hash">The hash to append to.</param>
    /// <param name="value">The bytes to frame.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="hash"/> is <see langword="null"/>.</exception>
    /// <remarks>
    /// The length is appended from the stack, then the bytes from <paramref name="value"/>, so nothing is copied.
    /// </remarks>
    /// <example>
    /// <code>
    /// byte[] partyInfo = [1, 2, 3];
    /// using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
    /// LengthPrefixed.AppendData(hash, partyInfo);
    /// byte[] digest = hash.GetHashAndReset();
    /// </code>
    /// </example>
    public static void AppendData(IncrementalHash hash, ReadOnlySpan<byte> value)
    {
        ArgumentNullException.ThrowIfNull(hash);

        Span<byte> prefix = stackalloc byte[PrefixLength];
        BinaryPrimitives.WriteInt32BigEndian(prefix, value.Length);
        hash.AppendData(prefix);
        hash.AppendData(value);
    }
}
