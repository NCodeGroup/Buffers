// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Buffers;
using System.Buffers.Text;
using System.Diagnostics;
using System.Numerics;
using System.Security.Cryptography;
using JetBrains.Annotations;

namespace NCode.Buffers;

/// <summary>
/// Provides methods that convert between binary data and its text representation, as characters or UTF-8 bytes: into
/// rented buffers, a caller's span or a caller's writer of any type, ref structs included, or into a string or an
/// array for a public value. Other methods validate text and size buffers.
/// </summary>
/// <remarks>
/// <para>
/// Each method validates its arguments before it rents anything or asks a writer for memory, so a null writer or an
/// undefined <see cref="BinaryTextFormat"/> throws with nothing rented and the writer untouched. When decoding throws,
/// the rented buffer is disposed, or the span the writer handed out is zeroed, before the exception leaves.
/// </para>
/// <para>
/// When <c>isSensitive</c> is <see langword="true"/>, the buffer is rented from <see cref="SecureMemoryPool{T}"/>
/// and securely zeroed when the owner is disposed. The <c>WriteEncoded</c> and <c>WriteDecoded</c> overloads that take
/// a <see cref="ReadOnlySequence{T}"/> use <c>isSensitive</c> only for the buffer that joins a sequence of more than
/// one segment, which is zeroed before they return.
/// </para>
/// </remarks>
/// <seealso href="/guides/encode-a-secret/"/>
[PublicAPI]
public static class BinaryTextEncoding
{
    /// <summary>
    /// The message of the <see cref="FormatException"/> thrown for strict Base64url text that holds a character
    /// outside the URL-safe alphabet.
    /// </summary>
    internal const string StrictBase64UrlAlphabetMessage =
        "The text is not strict Base64url: it holds a character outside the URL-safe alphabet, such as padding or whitespace.";

    /// <summary>
    /// The message of the <see cref="FormatException"/> thrown for strict Base64url text that doesn't decode to whole
    /// bytes with no unused bit set.
    /// </summary>
    internal const string StrictBase64UrlLengthMessage =
        "The text is not strict Base64url: its length leaves one character over, or its last character has unused bits set.";

    /// <summary>
    /// The message of the <see cref="FormatException"/> thrown for text that is not valid Base64.
    /// </summary>
    internal const string InvalidBase64Message = "The text is not valid Base64.";

    /// <summary>
    /// The message of the <see cref="FormatException"/> thrown for text that is not valid lenient Base64url.
    /// </summary>
    internal const string InvalidBase64UrlMessage = "The text is not valid Base64url.";

    /// <summary>
    /// The message of the <see cref="FormatException"/> thrown for text that is not valid hexadecimal.
    /// </summary>
    internal const string InvalidHexMessage = "The text is not valid hexadecimal.";

    /// <summary>
    /// The message of the <see cref="FormatException"/> thrown for text that is not valid unpadded Base32.
    /// </summary>
    internal const string InvalidBase32Message =
        "The text is not valid Base32: it holds a character outside the alphabet, such as padding or whitespace, its length leaves one, three or six characters over, or its last character has unused bits set.";

    /// <summary>
    /// The largest byte count whose Base64 or Base64url text fits in <see cref="int.MaxValue"/> characters.
    /// </summary>
    private const int MaxBase64ByteCount = 1_610_612_733;

    /// <summary>
    /// The largest byte count whose hexadecimal text fits in <see cref="int.MaxValue"/> characters.
    /// </summary>
    private const int MaxHexByteCount = int.MaxValue / 2;

    /// <summary>
    /// The characters strict Base64url text may contain.
    /// </summary>
    private const string Base64UrlAlphabetText =
        "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789-_";

    /// <summary>
    /// The characters hexadecimal text may contain.
    /// </summary>
    private const string HexDigitsText = "0123456789ABCDEFabcdef";

    /// <summary>
    /// Gets the characters that strict Base64url text may contain.
    /// </summary>
    private static SearchValues<char> Base64UrlAlphabet { get; } =
        SearchValues.Create(Base64UrlAlphabetText);

    /// <summary>
    /// Gets the UTF-8 bytes that strict Base64url text may contain.
    /// </summary>
    private static SearchValues<byte> Base64UrlAlphabetUtf8 { get; } =
        CreateAsciiSearchValues(Base64UrlAlphabetText);

    /// <summary>
    /// Gets the characters that hexadecimal text may contain.
    /// </summary>
    private static SearchValues<char> HexDigits { get; } = SearchValues.Create(HexDigitsText);

    /// <summary>
    /// Gets the UTF-8 bytes that hexadecimal text may contain.
    /// </summary>
    private static SearchValues<byte> HexDigitsUtf8 { get; } =
        CreateAsciiSearchValues(HexDigitsText);

    /// <summary>
    /// Creates the search values of the ASCII bytes of the characters.
    /// </summary>
    /// <param name="characters">The ASCII characters to search for.</param>
    /// <returns>The search values of the bytes of <paramref name="characters"/>.</returns>
    private static SearchValues<byte> CreateAsciiSearchValues(string characters)
    {
        var bytes = SecureEncoding.ASCII.GetBytes(characters);
        return SearchValues.Create(bytes);
    }

    /// <summary>
    /// Decodes the text into a rented buffer that holds exactly the decoded bytes.
    /// </summary>
    /// <param name="text">The text to decode.</param>
    /// <param name="format">The text format of <paramref name="text"/>.</param>
    /// <param name="isSensitive">
    /// When <see langword="true"/>, the buffer is rented from <see cref="SecureMemoryPool{T}"/>
    /// and securely zeroed when disposed.
    /// </param>
    /// <param name="bytes">
    /// When this method returns, contains a <see cref="Span{T}"/> of exactly the decoded bytes.
    /// It is valid until the returned owner is disposed.
    /// </param>
    /// <returns>
    /// An <see cref="IMemoryOwner{T}"/> that manages the lifetime of the rented buffer.
    /// Dispose this owner to return the buffer to the pool.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="format"/> is not a defined <see cref="BinaryTextFormat"/> value.</exception>
    /// <exception cref="FormatException">Thrown when <paramref name="text"/> is not valid in the given format.</exception>
    /// <remarks>
    /// Hexadecimal decoding accepts both uppercase and lowercase digits for either hexadecimal format.
    /// </remarks>
    /// <example>
    /// <code>
    /// using var owner = BinaryTextEncoding.RentDecoded("FBFF01", BinaryTextFormat.HexUpper, isSensitive: true, out Span&lt;byte&gt; bytes);
    /// var hash = SHA256.HashData(bytes);
    /// </code>
    /// </example>
    public static IMemoryOwner<byte> RentDecoded(
        ReadOnlySpan<char> text,
        BinaryTextFormat format,
        bool isSensitive,
        out Span<byte> bytes
    )
    {
        var owner = RentDecoded(text, format, isSensitive, out Memory<byte> memory);
        bytes = memory.Span;
        return owner;
    }

    /// <summary>
    /// Decodes the text into a rented buffer that holds exactly the decoded bytes, returning it as <see cref="Memory{T}"/>.
    /// </summary>
    /// <param name="text">The text to decode.</param>
    /// <param name="format">The text format of <paramref name="text"/>.</param>
    /// <param name="isSensitive">
    /// When <see langword="true"/>, the buffer is rented from <see cref="SecureMemoryPool{T}"/>
    /// and securely zeroed when disposed.
    /// </param>
    /// <param name="bytes">
    /// When this method returns, contains a <see cref="Memory{T}"/> of exactly the decoded bytes.
    /// It is valid until the returned owner is disposed.
    /// </param>
    /// <returns>
    /// An <see cref="IMemoryOwner{T}"/> that manages the lifetime of the rented buffer.
    /// Dispose this owner to return the buffer to the pool.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="format"/> is not a defined <see cref="BinaryTextFormat"/> value.</exception>
    /// <exception cref="FormatException">Thrown when <paramref name="text"/> is not valid in the given format.</exception>
    /// <remarks>
    /// Hexadecimal decoding accepts both uppercase and lowercase digits for either hexadecimal format.
    /// </remarks>
    /// <example>
    /// <code>
    /// using var owner = BinaryTextEncoding.RentDecoded("FBFF01", BinaryTextFormat.HexUpper, isSensitive: true, out Memory&lt;byte&gt; bytes);
    /// var hash = SHA256.HashData(bytes.Span);
    /// </code>
    /// </example>
    public static IMemoryOwner<byte> RentDecoded(
        ReadOnlySpan<char> text,
        BinaryTextFormat format,
        bool isSensitive,
        out Memory<byte> bytes
    )
    {
        ValidateFormat(format);

        var maxLength = GetMaxDecodedLengthCore(text.Length, format);
        var owner = BufferFactory.Rent(maxLength, isSensitive, out bytes);
        try
        {
            var written = Decode(text, format, bytes.Span);
            bytes = bytes[..written];
            return owner;
        }
        catch
        {
            owner.Dispose();
            throw;
        }
    }

    /// <summary>
    /// Encodes the bytes into a rented buffer that holds exactly the encoded text.
    /// </summary>
    /// <param name="bytes">The bytes to encode.</param>
    /// <param name="format">The text format to produce.</param>
    /// <param name="isSensitive">
    /// When <see langword="true"/>, the buffer is rented from <see cref="SecureMemoryPool{T}"/>
    /// and securely zeroed when disposed.
    /// </param>
    /// <param name="text">
    /// When this method returns, contains a <see cref="Span{T}"/> of exactly the encoded text.
    /// It is valid until the returned owner is disposed.
    /// </param>
    /// <returns>
    /// An <see cref="IMemoryOwner{T}"/> that manages the lifetime of the rented buffer.
    /// Dispose this owner to return the buffer to the pool.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="format"/> is not a defined <see cref="BinaryTextFormat"/> value, or when
    /// <paramref name="bytes"/> is so long that its text would be longer than <see cref="int.MaxValue"/> characters.
    /// </exception>
    /// <example>
    /// <code>
    /// var key = SHA256.HashData("data"u8);
    /// using var owner = BinaryTextEncoding.RentEncoded(key, BinaryTextFormat.HexLower, isSensitive: true, out Span&lt;char&gt; text);
    /// var length = text.Length;
    /// </code>
    /// </example>
    public static IMemoryOwner<char> RentEncoded(
        ReadOnlySpan<byte> bytes,
        BinaryTextFormat format,
        bool isSensitive,
        out Span<char> text
    )
    {
        var owner = RentEncoded(bytes, format, isSensitive, out Memory<char> memory);
        text = memory.Span;
        return owner;
    }

    /// <summary>
    /// Encodes the bytes into a rented buffer that holds exactly the encoded text, returning it as <see cref="Memory{T}"/>.
    /// </summary>
    /// <param name="bytes">The bytes to encode.</param>
    /// <param name="format">The text format to produce.</param>
    /// <param name="isSensitive">
    /// When <see langword="true"/>, the buffer is rented from <see cref="SecureMemoryPool{T}"/>
    /// and securely zeroed when disposed.
    /// </param>
    /// <param name="text">
    /// When this method returns, contains a <see cref="Memory{T}"/> of exactly the encoded text.
    /// It is valid until the returned owner is disposed.
    /// </param>
    /// <returns>
    /// An <see cref="IMemoryOwner{T}"/> that manages the lifetime of the rented buffer.
    /// Dispose this owner to return the buffer to the pool.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="format"/> is not a defined <see cref="BinaryTextFormat"/> value, or when
    /// <paramref name="bytes"/> is so long that its text would be longer than <see cref="int.MaxValue"/> characters.
    /// </exception>
    /// <example>
    /// <code>
    /// var key = SHA256.HashData("data"u8);
    /// using var owner = BinaryTextEncoding.RentEncoded(key, BinaryTextFormat.HexLower, isSensitive: true, out Memory&lt;char&gt; text);
    /// var length = text.Length;
    /// </code>
    /// </example>
    public static IMemoryOwner<char> RentEncoded(
        ReadOnlySpan<byte> bytes,
        BinaryTextFormat format,
        bool isSensitive,
        out Memory<char> text
    )
    {
        ValidateFormat(format);
        ThrowIfTooLongToEncode(bytes.Length, format, nameof(bytes));

        var length = GetEncodedLengthCore(bytes.Length, format);
        var owner = BufferFactory.Rent(length, isSensitive, out text);
        var written = Encode(bytes, format, text.Span);
        text = text[..written];
        return owner;
    }

    /// <summary>
    /// Decodes the text in the format, and writes the bytes to the writer.
    /// </summary>
    /// <param name="text">The text to decode.</param>
    /// <param name="format">The text format of <paramref name="text"/>.</param>
    /// <param name="writer">The writer that receives the decoded bytes.</param>
    /// <returns>The number of bytes written to <paramref name="writer"/>, which it is advanced by.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="writer"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="format"/> is not a defined <see cref="BinaryTextFormat"/> value.
    /// </exception>
    /// <exception cref="FormatException">
    /// Thrown when <paramref name="text"/> is not valid in the given format.
    /// The writer is not advanced, and the span it handed out is zeroed first.
    /// </exception>
    /// <remarks>
    /// The writer is asked once for a span of the largest length the text can decode to, and advanced once.
    /// Hexadecimal decoding accepts both uppercase and lowercase digits for either hexadecimal format.
    /// The method zeroes nothing it writes; for a secret, pass a writer from <see cref="BufferFactory"/>
    /// created with <c>isSensitive: true</c>.
    /// </remarks>
    /// <example>
    /// <code>
    /// using var writer = BufferFactory.CreatePooledBufferWriter(isSensitive: true);
    /// var count = BinaryTextEncoding.WriteDecoded("FBFF01", BinaryTextFormat.HexUpper, writer);
    /// </code>
    /// </example>
    public static int WriteDecoded(
        ReadOnlySpan<char> text,
        BinaryTextFormat format,
        IBufferWriter<byte> writer
    )
    {
        return WriteDecoded(text, format, ref writer);
    }

    /// <summary>
    /// Decodes the text in the format, and writes the bytes to the writer.
    /// </summary>
    /// <typeparam name="TWriter">
    /// The type of the writer, which may be a ref struct such as <see cref="FixedSpanBufferWriter{T}"/>
    /// or a mutable struct.
    /// </typeparam>
    /// <param name="text">The text to decode.</param>
    /// <param name="format">The text format of <paramref name="text"/>.</param>
    /// <param name="writer">
    /// The writer that receives the decoded bytes, passed by reference so a struct writer keeps its position.
    /// </param>
    /// <returns>The number of bytes written to <paramref name="writer"/>, which it is advanced by.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="writer"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="format"/> is not a defined <see cref="BinaryTextFormat"/> value.
    /// </exception>
    /// <exception cref="FormatException">
    /// Thrown when <paramref name="text"/> is not valid in the given format.
    /// The writer is not advanced, and the span it handed out is zeroed first.
    /// </exception>
    /// <remarks>
    /// The writer is asked once for a span of the largest length the text can decode to, and advanced once.
    /// A writer that can't hand out a span long enough, such as a <see cref="FixedSpanBufferWriter{T}"/>
    /// with too little free capacity, throws its own exception before anything is decoded.
    /// Hexadecimal decoding accepts both uppercase and lowercase digits for either hexadecimal format.
    /// The method zeroes nothing it writes; for a secret, pass a writer from <see cref="BufferFactory"/>
    /// created with <c>isSensitive: true</c>.
    /// </remarks>
    /// <example>
    /// <code>
    /// Span&lt;byte&gt; buffer = stackalloc byte[16];
    /// var writer = buffer.GetFixedBufferWriter();
    /// var count = BinaryTextEncoding.WriteDecoded("FBFF01", BinaryTextFormat.HexUpper, ref writer);
    /// </code>
    /// </example>
    public static int WriteDecoded<TWriter>(
        ReadOnlySpan<char> text,
        BinaryTextFormat format,
        ref TWriter writer
    )
        where TWriter : IBufferWriter<byte>, allows ref struct
    {
        if (writer is null)
        {
            throw new ArgumentNullException(nameof(writer));
        }

        ValidateFormat(format);

        return DecodeTo(text, format, ref writer);
    }

    /// <summary>
    /// Decodes the text in the format, and writes the bytes to the writer.
    /// </summary>
    /// <param name="text">The text to decode, in one or more segments.</param>
    /// <param name="format">The text format of <paramref name="text"/>.</param>
    /// <param name="isSensitive">
    /// When <see langword="true"/> and <paramref name="text"/> has more than one segment, the segments are joined
    /// in a buffer rented from <see cref="SecureMemoryPool{T}"/> and securely zeroed before the method returns.
    /// </param>
    /// <param name="writer">The writer that receives the decoded bytes.</param>
    /// <returns>The number of bytes written to <paramref name="writer"/>, which it is advanced by.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="writer"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="format"/> is not a defined <see cref="BinaryTextFormat"/> value.
    /// </exception>
    /// <exception cref="FormatException">
    /// Thrown when <paramref name="text"/> is not valid in the given format.
    /// The writer is not advanced, and the span it handed out is zeroed first.
    /// </exception>
    /// <exception cref="OverflowException">
    /// Thrown when <paramref name="text"/> has more than one segment and is longer than <see cref="int.MaxValue"/>
    /// characters.
    /// </exception>
    /// <remarks>
    /// The writer is asked once for a span of the largest length the text can decode to, and advanced once.
    /// Hexadecimal decoding accepts both uppercase and lowercase digits for either hexadecimal format.
    /// The method zeroes nothing it writes; for a secret, pass a writer from <see cref="BufferFactory"/>
    /// created with <c>isSensitive: true</c>.
    /// </remarks>
    /// <example>
    /// <code>
    /// using var writer = BufferFactory.CreatePooledBufferWriter(isSensitive: true);
    /// var text = new ReadOnlySequence&lt;char&gt;("-_8B".AsMemory());
    /// var count = BinaryTextEncoding.WriteDecoded(text, BinaryTextFormat.Base64UrlStrict, isSensitive: true, writer);
    /// </code>
    /// </example>
    public static int WriteDecoded(
        ReadOnlySequence<char> text,
        BinaryTextFormat format,
        bool isSensitive,
        IBufferWriter<byte> writer
    )
    {
        return WriteDecoded(text, format, isSensitive, ref writer);
    }

    /// <summary>
    /// Decodes the text in the format, and writes the bytes to the writer.
    /// </summary>
    /// <typeparam name="TWriter">
    /// The type of the writer, which may be a ref struct such as <see cref="FixedSpanBufferWriter{T}"/>
    /// or a mutable struct.
    /// </typeparam>
    /// <param name="text">The text to decode, in one or more segments.</param>
    /// <param name="format">The text format of <paramref name="text"/>.</param>
    /// <param name="isSensitive">
    /// When <see langword="true"/> and <paramref name="text"/> has more than one segment, the segments are joined
    /// in a buffer rented from <see cref="SecureMemoryPool{T}"/> and securely zeroed before the method returns.
    /// </param>
    /// <param name="writer">
    /// The writer that receives the decoded bytes, passed by reference so a struct writer keeps its position.
    /// </param>
    /// <returns>The number of bytes written to <paramref name="writer"/>, which it is advanced by.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="writer"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="format"/> is not a defined <see cref="BinaryTextFormat"/> value.
    /// </exception>
    /// <exception cref="FormatException">
    /// Thrown when <paramref name="text"/> is not valid in the given format.
    /// The writer is not advanced, and the span it handed out is zeroed first.
    /// </exception>
    /// <exception cref="OverflowException">
    /// Thrown when <paramref name="text"/> has more than one segment and is longer than <see cref="int.MaxValue"/>
    /// characters.
    /// </exception>
    /// <remarks>
    /// The writer is asked once for a span of the largest length the text can decode to, and advanced once.
    /// A writer that can't hand out a span long enough, such as a <see cref="FixedSpanBufferWriter{T}"/>
    /// with too little free capacity, throws its own exception before anything is decoded.
    /// Hexadecimal decoding accepts both uppercase and lowercase digits for either hexadecimal format.
    /// The method zeroes nothing it writes; for a secret, pass a writer from <see cref="BufferFactory"/>
    /// created with <c>isSensitive: true</c>.
    /// </remarks>
    /// <example>
    /// <code>
    /// Span&lt;byte&gt; buffer = stackalloc byte[16];
    /// var writer = buffer.GetFixedBufferWriter();
    /// var text = new ReadOnlySequence&lt;char&gt;("-_8B".AsMemory());
    /// var count = BinaryTextEncoding.WriteDecoded(
    ///     text,
    ///     BinaryTextFormat.Base64UrlStrict,
    ///     isSensitive: true,
    ///     ref writer
    /// );
    /// </code>
    /// </example>
    public static int WriteDecoded<TWriter>(
        ReadOnlySequence<char> text,
        BinaryTextFormat format,
        bool isSensitive,
        ref TWriter writer
    )
        where TWriter : IBufferWriter<byte>, allows ref struct
    {
        if (writer is null)
        {
            throw new ArgumentNullException(nameof(writer));
        }

        ValidateFormat(format);

        using var lease = text.GetSpanLease(isSensitive);
        return DecodeTo(lease.Span, format, ref writer);
    }

    /// <summary>
    /// Encodes the bytes as text in the format, and writes the text to the writer.
    /// </summary>
    /// <param name="bytes">The bytes to encode.</param>
    /// <param name="format">The text format to produce.</param>
    /// <param name="writer">The writer that receives the encoded text.</param>
    /// <returns>The number of characters written to <paramref name="writer"/>, which it is advanced by.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="writer"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="format"/> is not a defined <see cref="BinaryTextFormat"/> value, or when
    /// <paramref name="bytes"/> is so long that its text would be longer than <see cref="int.MaxValue"/> characters.
    /// </exception>
    /// <remarks>
    /// The writer is asked once for a span of the encoded length, and advanced once.
    /// The method zeroes nothing it writes; for a secret, pass a writer from <see cref="BufferFactory"/>
    /// created with <c>isSensitive: true</c>.
    /// </remarks>
    /// <example>
    /// <code>
    /// using var writer = BufferFactory.CreateContiguousBufferWriter&lt;char&gt;(isSensitive: true);
    /// var key = SHA256.HashData("data"u8);
    /// var count = BinaryTextEncoding.WriteEncoded(key, BinaryTextFormat.Base64Url, writer);
    /// </code>
    /// </example>
    public static int WriteEncoded(
        ReadOnlySpan<byte> bytes,
        BinaryTextFormat format,
        IBufferWriter<char> writer
    )
    {
        return WriteEncoded(bytes, format, ref writer);
    }

    /// <summary>
    /// Encodes the bytes as text in the format, and writes the text to the writer.
    /// </summary>
    /// <typeparam name="TWriter">
    /// The type of the writer, which may be a ref struct such as <see cref="FixedSpanBufferWriter{T}"/>
    /// or a mutable struct.
    /// </typeparam>
    /// <param name="bytes">The bytes to encode.</param>
    /// <param name="format">The text format to produce.</param>
    /// <param name="writer">
    /// The writer that receives the encoded text, passed by reference so a struct writer keeps its position.
    /// </param>
    /// <returns>The number of characters written to <paramref name="writer"/>, which it is advanced by.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="writer"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="format"/> is not a defined <see cref="BinaryTextFormat"/> value, or when
    /// <paramref name="bytes"/> is so long that its text would be longer than <see cref="int.MaxValue"/> characters.
    /// </exception>
    /// <remarks>
    /// The writer is asked once for a span of the encoded length, and advanced once.
    /// A writer that can't hand out a span long enough, such as a <see cref="FixedSpanBufferWriter{T}"/>
    /// with too little free capacity, throws its own exception before anything is written.
    /// The method zeroes nothing it writes; for a secret, pass a writer from <see cref="BufferFactory"/>
    /// created with <c>isSensitive: true</c>.
    /// </remarks>
    /// <example>
    /// <code>
    /// Span&lt;char&gt; buffer = stackalloc char[64];
    /// var writer = buffer.GetFixedBufferWriter();
    /// var key = SHA256.HashData("data"u8);
    /// var count = BinaryTextEncoding.WriteEncoded(key, BinaryTextFormat.HexLower, ref writer);
    /// </code>
    /// </example>
    public static int WriteEncoded<TWriter>(
        ReadOnlySpan<byte> bytes,
        BinaryTextFormat format,
        ref TWriter writer
    )
        where TWriter : IBufferWriter<char>, allows ref struct
    {
        if (writer is null)
        {
            throw new ArgumentNullException(nameof(writer));
        }

        ValidateFormat(format);
        ThrowIfTooLongToEncode(bytes.Length, format, nameof(bytes));

        return EncodeTo(bytes, format, ref writer);
    }

    /// <summary>
    /// Encodes the bytes as text in the format, and writes the text to the writer.
    /// </summary>
    /// <param name="bytes">The bytes to encode, in one or more segments.</param>
    /// <param name="format">The text format to produce.</param>
    /// <param name="isSensitive">
    /// When <see langword="true"/> and <paramref name="bytes"/> has more than one segment, the segments are joined
    /// in a buffer rented from <see cref="SecureMemoryPool{T}"/> and securely zeroed before the method returns.
    /// </param>
    /// <param name="writer">The writer that receives the encoded text.</param>
    /// <returns>The number of characters written to <paramref name="writer"/>, which it is advanced by.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="writer"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="format"/> is not a defined <see cref="BinaryTextFormat"/> value, or when
    /// <paramref name="bytes"/> is so long that its text would be longer than <see cref="int.MaxValue"/> characters.
    /// </exception>
    /// <remarks>
    /// The writer is asked once for a span of the encoded length, and advanced once.
    /// The method zeroes nothing it writes; for a secret, pass a writer from <see cref="BufferFactory"/>
    /// created with <c>isSensitive: true</c>.
    /// </remarks>
    /// <example>
    /// <code>
    /// using var writer = BufferFactory.CreateContiguousBufferWriter&lt;char&gt;(isSensitive: true);
    /// var bytes = new ReadOnlySequence&lt;byte&gt;(SHA256.HashData("data"u8));
    /// var count = BinaryTextEncoding.WriteEncoded(bytes, BinaryTextFormat.HexLower, isSensitive: true, writer);
    /// </code>
    /// </example>
    public static int WriteEncoded(
        ReadOnlySequence<byte> bytes,
        BinaryTextFormat format,
        bool isSensitive,
        IBufferWriter<char> writer
    )
    {
        return WriteEncoded(bytes, format, isSensitive, ref writer);
    }

    /// <summary>
    /// Encodes the bytes as text in the format, and writes the text to the writer.
    /// </summary>
    /// <typeparam name="TWriter">
    /// The type of the writer, which may be a ref struct such as <see cref="FixedSpanBufferWriter{T}"/>
    /// or a mutable struct.
    /// </typeparam>
    /// <param name="bytes">The bytes to encode, in one or more segments.</param>
    /// <param name="format">The text format to produce.</param>
    /// <param name="isSensitive">
    /// When <see langword="true"/> and <paramref name="bytes"/> has more than one segment, the segments are joined
    /// in a buffer rented from <see cref="SecureMemoryPool{T}"/> and securely zeroed before the method returns.
    /// </param>
    /// <param name="writer">
    /// The writer that receives the encoded text, passed by reference so a struct writer keeps its position.
    /// </param>
    /// <returns>The number of characters written to <paramref name="writer"/>, which it is advanced by.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="writer"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="format"/> is not a defined <see cref="BinaryTextFormat"/> value, or when
    /// <paramref name="bytes"/> is so long that its text would be longer than <see cref="int.MaxValue"/> characters.
    /// </exception>
    /// <remarks>
    /// The writer is asked once for a span of the encoded length, and advanced once.
    /// A writer that can't hand out a span long enough, such as a <see cref="FixedSpanBufferWriter{T}"/>
    /// with too little free capacity, throws its own exception before anything is written.
    /// The method zeroes nothing it writes; for a secret, pass a writer from <see cref="BufferFactory"/>
    /// created with <c>isSensitive: true</c>.
    /// </remarks>
    /// <example>
    /// <code>
    /// Span&lt;char&gt; buffer = stackalloc char[64];
    /// var writer = buffer.GetFixedBufferWriter();
    /// var bytes = new ReadOnlySequence&lt;byte&gt;(SHA256.HashData("data"u8));
    /// var count = BinaryTextEncoding.WriteEncoded(bytes, BinaryTextFormat.Base64Url, isSensitive: true, ref writer);
    /// </code>
    /// </example>
    public static int WriteEncoded<TWriter>(
        ReadOnlySequence<byte> bytes,
        BinaryTextFormat format,
        bool isSensitive,
        ref TWriter writer
    )
        where TWriter : IBufferWriter<char>, allows ref struct
    {
        if (writer is null)
        {
            throw new ArgumentNullException(nameof(writer));
        }

        ValidateFormat(format);
        ThrowIfTooLongToEncode(bytes.Length, format, nameof(bytes));

        using var lease = bytes.GetSpanLease(isSensitive);
        return EncodeTo(lease.Span, format, ref writer);
    }

    /// <summary>
    /// Gets the number of characters that bytes of the given length encode to in the format.
    /// </summary>
    /// <param name="byteCount">The number of bytes to encode.</param>
    /// <param name="format">The text format to produce.</param>
    /// <returns>
    /// The number of characters of the encoded text, which is the size of the destination to encode into.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="byteCount"/> is negative or so large that the text would be longer than
    /// <see cref="int.MaxValue"/> characters, or when <paramref name="format"/> is not a defined
    /// <see cref="BinaryTextFormat"/> value.
    /// </exception>
    /// <example>
    /// <code>
    /// Span&lt;char&gt; text = stackalloc char[BinaryTextEncoding.GetEncodedLength(32, BinaryTextFormat.Base64Url)];
    /// </code>
    /// </example>
    public static int GetEncodedLength(int byteCount, BinaryTextFormat format)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(byteCount);
        ValidateFormat(format);
        ThrowIfTooLongToEncode(byteCount, format, nameof(byteCount));

        return GetEncodedLengthCore(byteCount, format);
    }

    /// <summary>
    /// Gets the largest number of bytes that text of the given length decodes to in the format.
    /// </summary>
    /// <param name="textLength">The number of characters in the text.</param>
    /// <param name="format">The text format of the text.</param>
    /// <returns>
    /// The size of a destination that holds the decoded bytes of any valid text of that length and format.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="textLength"/> is negative, or when <paramref name="format"/> is not a defined
    /// <see cref="BinaryTextFormat"/> value.
    /// </exception>
    /// <remarks>
    /// The text may decode to fewer bytes, such as Base64 text with padding or whitespace;
    /// use the count that a decoding member returns.
    /// </remarks>
    /// <example>
    /// <code>
    /// var maxLength = BinaryTextEncoding.GetMaxDecodedLength(8, BinaryTextFormat.Base64);
    /// </code>
    /// </example>
    public static int GetMaxDecodedLength(int textLength, BinaryTextFormat format)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(textLength);
        ValidateFormat(format);

        return GetMaxDecodedLengthCore(textLength, format);
    }

    /// <summary>
    /// Gets the exact number of bytes that text of the given length decodes to, for a format whose decoded length
    /// depends on the text length alone.
    /// </summary>
    /// <param name="textLength">The number of characters in the text.</param>
    /// <param name="format">
    /// The text format of the text, which is <see cref="BinaryTextFormat.Base64UrlStrict"/>,
    /// <see cref="BinaryTextFormat.HexUpper"/>, <see cref="BinaryTextFormat.HexLower"/> or
    /// <see cref="BinaryTextFormat.Base32"/>.
    /// </param>
    /// <returns>The number of bytes that the text decodes to.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="textLength"/> is negative, or when <paramref name="format"/> is not a defined
    /// <see cref="BinaryTextFormat"/> value.
    /// </exception>
    /// <exception cref="ArgumentException">
    /// Thrown when <paramref name="format"/> is <see cref="BinaryTextFormat.Base64"/> or
    /// <see cref="BinaryTextFormat.Base64Url"/>, whose decoded length depends on the padding and whitespace of the text.
    /// </exception>
    /// <exception cref="FormatException">
    /// Thrown when no text of that length is valid in the format: strict Base64url text one character over a whole
    /// group, hexadecimal text of an odd length, or Base32 text one, three or six characters over a whole group.
    /// </exception>
    /// <example>
    /// <code>
    /// Span&lt;byte&gt; key = stackalloc byte[BinaryTextEncoding.GetDecodedLength(43, BinaryTextFormat.Base64UrlStrict)];
    /// </code>
    /// </example>
    public static int GetDecodedLength(int textLength, BinaryTextFormat format)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(textLength);
        ValidateFormat(format);

        switch (format)
        {
            case BinaryTextFormat.Base64UrlStrict:
                if (textLength % 4 == 1)
                    throw new FormatException(StrictBase64UrlLengthMessage);
                return Base64Url.GetMaxDecodedLength(textLength);

            case BinaryTextFormat.HexUpper:
            case BinaryTextFormat.HexLower:
                if (textLength % 2 != 0)
                    throw new FormatException(InvalidHexMessage);
                return textLength / 2;

            case BinaryTextFormat.Base32:
                if (!Base32Codec.IsValidLength(textLength))
                    throw new FormatException(InvalidBase32Message);
                return Base32Codec.GetMaxDecodedLength(textLength);

            default:
                throw new ArgumentException(
                    "The decoded length of Base64 and Base64url text depends on its padding and whitespace; size the destination with GetMaxDecodedLength and use the count written.",
                    nameof(format)
                );
        }
    }

    /// <summary>
    /// Determines whether the decoding methods accept the text in the given format.
    /// </summary>
    /// <param name="text">The text to check.</param>
    /// <param name="format">The text format, which is a defined <see cref="BinaryTextFormat"/> value.</param>
    /// <returns>
    /// <see langword="true"/> when the decoding methods accept <paramref name="text"/> in <paramref name="format"/>;
    /// otherwise, <see langword="false"/>.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="format"/> is not a defined <see cref="BinaryTextFormat"/> value.
    /// </exception>
    /// <remarks>
    /// The method reads the text once and allocates nothing. It throws nothing for invalid text.
    /// </remarks>
    /// <example>
    /// <code>
    /// var isValid = BinaryTextEncoding.IsValid("-_8B", BinaryTextFormat.Base64UrlStrict);
    /// </code>
    /// </example>
    public static bool IsValid(ReadOnlySpan<char> text, BinaryTextFormat format)
    {
        ValidateFormat(format);

        return TryValidate(text, format, out _);
    }

    /// <summary>
    /// Determines whether the decoding methods accept the UTF-8 text in the given format.
    /// </summary>
    /// <param name="utf8Text">The UTF-8 bytes of the text to check.</param>
    /// <param name="format">The text format, which is a defined <see cref="BinaryTextFormat"/> value.</param>
    /// <returns>
    /// <see langword="true"/> when the decoding methods accept <paramref name="utf8Text"/> in
    /// <paramref name="format"/>; otherwise, <see langword="false"/>.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="format"/> is not a defined <see cref="BinaryTextFormat"/> value.
    /// </exception>
    /// <remarks>
    /// The method reads the text once and allocates nothing. It throws nothing for invalid text.
    /// </remarks>
    /// <example>
    /// <code>
    /// var isValid = BinaryTextEncoding.IsValidUtf8("-_8B"u8, BinaryTextFormat.Base64UrlStrict);
    /// </code>
    /// </example>
    public static bool IsValidUtf8(ReadOnlySpan<byte> utf8Text, BinaryTextFormat format)
    {
        ValidateFormat(format);

        return TryValidateUtf8(utf8Text, format, out _);
    }

    /// <summary>
    /// Encodes the bytes into the caller's span, when the span is long enough.
    /// </summary>
    /// <param name="bytes">The bytes to encode.</param>
    /// <param name="format">The text format, which is a defined <see cref="BinaryTextFormat"/> value.</param>
    /// <param name="destination">The span that receives the encoded text.</param>
    /// <param name="charsWritten">
    /// The number of characters written to <paramref name="destination"/>, or 0 when the method returns
    /// <see langword="false"/>.
    /// </param>
    /// <returns>
    /// <see langword="true"/> when the text fits in <paramref name="destination"/>; otherwise,
    /// <see langword="false"/>, and <paramref name="destination"/> is left as it was.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="format"/> is not a defined <see cref="BinaryTextFormat"/> value, or when
    /// <paramref name="bytes"/> is so long that its text would be longer than <see cref="int.MaxValue"/> characters.
    /// <paramref name="destination"/> is left as it was.
    /// </exception>
    /// <example>
    /// <code>
    /// Span&lt;char&gt; text = stackalloc char[64];
    /// var hash = SHA256.HashData("data"u8);
    /// var success = BinaryTextEncoding.TryEncode(hash, BinaryTextFormat.HexLower, text, out var count);
    /// </code>
    /// </example>
    public static bool TryEncode(
        ReadOnlySpan<byte> bytes,
        BinaryTextFormat format,
        Span<char> destination,
        out int charsWritten
    )
    {
        ValidateFormat(format);
        ThrowIfTooLongToEncode(bytes.Length, format, nameof(bytes));

        var length = GetEncodedLengthCore(bytes.Length, format);
        if (destination.Length < length)
        {
            charsWritten = 0;
            return false;
        }

        charsWritten = Encode(bytes, format, destination[..length]);
        return true;
    }

    /// <summary>
    /// Decodes the text into the caller's span, when the span is long enough.
    /// </summary>
    /// <param name="text">The text to decode.</param>
    /// <param name="format">The text format, which is a defined <see cref="BinaryTextFormat"/> value.</param>
    /// <param name="destination">The span that receives the decoded bytes.</param>
    /// <param name="bytesWritten">
    /// The number of bytes written to <paramref name="destination"/>, or 0 when the method returns
    /// <see langword="false"/>.
    /// </param>
    /// <returns>
    /// <see langword="true"/> when the decoded bytes fit in <paramref name="destination"/>; otherwise,
    /// <see langword="false"/>, and <paramref name="destination"/> is left as it was.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="format"/> is not a defined <see cref="BinaryTextFormat"/> value.
    /// <paramref name="destination"/> is left as it was.
    /// </exception>
    /// <exception cref="FormatException">
    /// Thrown when <paramref name="text"/> is not valid in <paramref name="format"/>, whatever the length of
    /// <paramref name="destination"/>. <paramref name="destination"/> is zeroed first.
    /// </exception>
    /// <example>
    /// <code>
    /// Span&lt;byte&gt; bytes = stackalloc byte[3];
    /// using var lifetime = bytes.GetSecureLifetime();
    /// var success = BinaryTextEncoding.TryDecode("-_8B", BinaryTextFormat.Base64UrlStrict, bytes, out var count);
    /// </code>
    /// </example>
    public static bool TryDecode(
        ReadOnlySpan<char> text,
        BinaryTextFormat format,
        Span<byte> destination,
        out int bytesWritten
    )
    {
        ValidateFormat(format);

        if (!TryValidate(text, format, out var length))
        {
            var isOutsideAlphabet =
                format is BinaryTextFormat.Base64UrlStrict
                && text.ContainsAnyExcept(Base64UrlAlphabet);
            CryptographicOperations.ZeroMemory(destination);
            throw CreateInvalidTextException(format, isOutsideAlphabet);
        }

        if (destination.Length < length)
        {
            bytesWritten = 0;
            return false;
        }

        bytesWritten = DecodeToFit(text, format, destination);
        return true;
    }

    /// <summary>
    /// Encodes the bytes into the caller's span as UTF-8 text, when the span is long enough.
    /// </summary>
    /// <param name="bytes">The bytes to encode.</param>
    /// <param name="format">The text format, which is a defined <see cref="BinaryTextFormat"/> value.</param>
    /// <param name="utf8Destination">The span that receives the UTF-8 bytes of the encoded text.</param>
    /// <param name="bytesWritten">
    /// The number of bytes written to <paramref name="utf8Destination"/>, or 0 when the method returns
    /// <see langword="false"/>.
    /// </param>
    /// <returns>
    /// <see langword="true"/> when the text fits in <paramref name="utf8Destination"/>; otherwise,
    /// <see langword="false"/>, and <paramref name="utf8Destination"/> is left as it was.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="format"/> is not a defined <see cref="BinaryTextFormat"/> value, or when
    /// <paramref name="bytes"/> is so long that its text would be longer than <see cref="int.MaxValue"/> characters.
    /// <paramref name="utf8Destination"/> is left as it was.
    /// </exception>
    /// <example>
    /// <code>
    /// Span&lt;byte&gt; utf8 = stackalloc byte[64];
    /// var hash = SHA256.HashData("data"u8);
    /// var success = BinaryTextEncoding.TryEncodeUtf8(hash, BinaryTextFormat.HexLower, utf8, out var count);
    /// </code>
    /// </example>
    public static bool TryEncodeUtf8(
        ReadOnlySpan<byte> bytes,
        BinaryTextFormat format,
        Span<byte> utf8Destination,
        out int bytesWritten
    )
    {
        ValidateFormat(format);
        ThrowIfTooLongToEncode(bytes.Length, format, nameof(bytes));

        var length = GetEncodedLengthCore(bytes.Length, format);
        if (utf8Destination.Length < length)
        {
            bytesWritten = 0;
            return false;
        }

        bytesWritten = EncodeUtf8(bytes, format, utf8Destination[..length]);
        return true;
    }

    /// <summary>
    /// Decodes UTF-8 text into the caller's span, when the span is long enough.
    /// The text is copied into a rented buffer of characters, which is zeroed when it is returned.
    /// </summary>
    /// <param name="utf8Text">The UTF-8 bytes of the text to decode.</param>
    /// <param name="format">The text format, which is a defined <see cref="BinaryTextFormat"/> value.</param>
    /// <param name="destination">The span that receives the decoded bytes.</param>
    /// <param name="bytesWritten">
    /// The number of bytes written to <paramref name="destination"/>, or 0 when the method returns
    /// <see langword="false"/>.
    /// </param>
    /// <returns>
    /// <see langword="true"/> when the decoded bytes fit in <paramref name="destination"/>; otherwise,
    /// <see langword="false"/>, and <paramref name="destination"/> is left as it was.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="format"/> is not a defined <see cref="BinaryTextFormat"/> value.
    /// <paramref name="destination"/> is left as it was.
    /// </exception>
    /// <exception cref="FormatException">
    /// Thrown when <paramref name="utf8Text"/> is not valid in <paramref name="format"/>, whatever the length of
    /// <paramref name="destination"/>. <paramref name="destination"/> is zeroed first.
    /// </exception>
    /// <example>
    /// <code>
    /// Span&lt;byte&gt; bytes = stackalloc byte[3];
    /// using var lifetime = bytes.GetSecureLifetime();
    /// var success = BinaryTextEncoding.TryDecodeUtf8("-_8B"u8, BinaryTextFormat.Base64UrlStrict, bytes, out var count);
    /// </code>
    /// </example>
    public static bool TryDecodeUtf8(
        ReadOnlySpan<byte> utf8Text,
        BinaryTextFormat format,
        Span<byte> destination,
        out int bytesWritten
    )
    {
        ValidateFormat(format);

        if (!TryValidateUtf8(utf8Text, format, out var length))
        {
            var isOutsideAlphabet =
                format is BinaryTextFormat.Base64UrlStrict
                && utf8Text.ContainsAnyExcept(Base64UrlAlphabetUtf8);
            CryptographicOperations.ZeroMemory(destination);
            throw CreateInvalidTextException(format, isOutsideAlphabet);
        }

        if (destination.Length < length)
        {
            bytesWritten = 0;
            return false;
        }

        using var owner = RentWidened(utf8Text, out var text);
        bytesWritten = DecodeToFit(text, format, destination);
        return true;
    }

    /// <summary>
    /// Encodes the bytes as UTF-8 text in the format, and writes the text to the writer.
    /// </summary>
    /// <param name="bytes">The bytes to encode.</param>
    /// <param name="format">The text format to produce.</param>
    /// <param name="writer">The writer that receives the encoded UTF-8 text.</param>
    /// <returns>The number of bytes written to <paramref name="writer"/>, which it is advanced by.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="writer"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="format"/> is not a defined <see cref="BinaryTextFormat"/> value, or when
    /// <paramref name="bytes"/> is so long that its text would be longer than <see cref="int.MaxValue"/> characters.
    /// </exception>
    /// <remarks>
    /// The writer is asked once for a span of the encoded length, and advanced once.
    /// The method zeroes nothing it writes; for a secret, pass a writer from <see cref="BufferFactory"/>
    /// created with <c>isSensitive: true</c>.
    /// </remarks>
    /// <example>
    /// <code>
    /// using var writer = BufferFactory.CreatePooledBufferWriter(isSensitive: true);
    /// var hash = SHA256.HashData("data"u8);
    /// var count = BinaryTextEncoding.WriteEncodedUtf8(hash, BinaryTextFormat.Base64Url, writer);
    /// </code>
    /// </example>
    public static int WriteEncodedUtf8(
        ReadOnlySpan<byte> bytes,
        BinaryTextFormat format,
        IBufferWriter<byte> writer
    )
    {
        return WriteEncodedUtf8(bytes, format, ref writer);
    }

    /// <summary>
    /// Encodes the bytes as UTF-8 text in the format, and writes the text to the writer.
    /// </summary>
    /// <typeparam name="TWriter">
    /// The type of the writer, which may be a ref struct such as <see cref="FixedSpanBufferWriter{T}"/>
    /// or a mutable struct.
    /// </typeparam>
    /// <param name="bytes">The bytes to encode.</param>
    /// <param name="format">The text format to produce.</param>
    /// <param name="writer">
    /// The writer that receives the encoded UTF-8 text, passed by reference so a struct writer keeps its position.
    /// </param>
    /// <returns>The number of bytes written to <paramref name="writer"/>, which it is advanced by.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="writer"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="format"/> is not a defined <see cref="BinaryTextFormat"/> value, or when
    /// <paramref name="bytes"/> is so long that its text would be longer than <see cref="int.MaxValue"/> characters.
    /// </exception>
    /// <remarks>
    /// The writer is asked once for a span of the encoded length, and advanced once.
    /// A writer that can't hand out a span long enough, such as a <see cref="FixedSpanBufferWriter{T}"/>
    /// with too little free capacity, throws its own exception before anything is written.
    /// The method zeroes nothing it writes; for a secret, pass a writer from <see cref="BufferFactory"/>
    /// created with <c>isSensitive: true</c>.
    /// </remarks>
    /// <example>
    /// <code>
    /// Span&lt;byte&gt; buffer = stackalloc byte[64];
    /// var writer = buffer.GetFixedBufferWriter();
    /// var hash = SHA256.HashData("data"u8);
    /// var count = BinaryTextEncoding.WriteEncodedUtf8(hash, BinaryTextFormat.HexLower, ref writer);
    /// </code>
    /// </example>
    public static int WriteEncodedUtf8<TWriter>(
        ReadOnlySpan<byte> bytes,
        BinaryTextFormat format,
        ref TWriter writer
    )
        where TWriter : IBufferWriter<byte>, allows ref struct
    {
        if (writer is null)
        {
            throw new ArgumentNullException(nameof(writer));
        }

        ValidateFormat(format);
        ThrowIfTooLongToEncode(bytes.Length, format, nameof(bytes));

        return EncodeUtf8To(bytes, format, ref writer);
    }

    /// <summary>
    /// Decodes the UTF-8 text in the format, and writes the bytes to the writer.
    /// The text is copied into a rented buffer of characters, which is zeroed when it is returned.
    /// </summary>
    /// <param name="utf8Text">The UTF-8 bytes of the text to decode.</param>
    /// <param name="format">The text format of <paramref name="utf8Text"/>.</param>
    /// <param name="writer">The writer that receives the decoded bytes.</param>
    /// <returns>The number of bytes written to <paramref name="writer"/>, which it is advanced by.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="writer"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="format"/> is not a defined <see cref="BinaryTextFormat"/> value.
    /// </exception>
    /// <exception cref="FormatException">
    /// Thrown when <paramref name="utf8Text"/> is not valid in the given format.
    /// The writer is not advanced, and the span it handed out is zeroed first.
    /// </exception>
    /// <remarks>
    /// The writer is asked once for a span of the largest length the text can decode to, and advanced once.
    /// Hexadecimal decoding accepts both uppercase and lowercase digits for either hexadecimal format.
    /// The method zeroes nothing it writes; for a secret, pass a writer from <see cref="BufferFactory"/>
    /// created with <c>isSensitive: true</c>.
    /// </remarks>
    /// <example>
    /// <code>
    /// using var writer = BufferFactory.CreatePooledBufferWriter(isSensitive: true);
    /// var count = BinaryTextEncoding.WriteDecodedUtf8("-_8B"u8, BinaryTextFormat.Base64UrlStrict, writer);
    /// </code>
    /// </example>
    public static int WriteDecodedUtf8(
        ReadOnlySpan<byte> utf8Text,
        BinaryTextFormat format,
        IBufferWriter<byte> writer
    )
    {
        return WriteDecodedUtf8(utf8Text, format, ref writer);
    }

    /// <summary>
    /// Decodes the UTF-8 text in the format, and writes the bytes to the writer.
    /// The text is copied into a rented buffer of characters, which is zeroed when it is returned.
    /// </summary>
    /// <typeparam name="TWriter">
    /// The type of the writer, which may be a ref struct such as <see cref="FixedSpanBufferWriter{T}"/>
    /// or a mutable struct.
    /// </typeparam>
    /// <param name="utf8Text">The UTF-8 bytes of the text to decode.</param>
    /// <param name="format">The text format of <paramref name="utf8Text"/>.</param>
    /// <param name="writer">
    /// The writer that receives the decoded bytes, passed by reference so a struct writer keeps its position.
    /// </param>
    /// <returns>The number of bytes written to <paramref name="writer"/>, which it is advanced by.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="writer"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="format"/> is not a defined <see cref="BinaryTextFormat"/> value.
    /// </exception>
    /// <exception cref="FormatException">
    /// Thrown when <paramref name="utf8Text"/> is not valid in the given format.
    /// The writer is not advanced, and the span it handed out is zeroed first.
    /// </exception>
    /// <remarks>
    /// The writer is asked once for a span of the largest length the text can decode to, and advanced once.
    /// A writer that can't hand out a span long enough, such as a <see cref="FixedSpanBufferWriter{T}"/>
    /// with too little free capacity, throws its own exception before anything is decoded.
    /// Hexadecimal decoding accepts both uppercase and lowercase digits for either hexadecimal format.
    /// The method zeroes nothing it writes; for a secret, pass a writer from <see cref="BufferFactory"/>
    /// created with <c>isSensitive: true</c>.
    /// </remarks>
    /// <example>
    /// <code>
    /// Span&lt;byte&gt; buffer = stackalloc byte[16];
    /// var writer = buffer.GetFixedBufferWriter();
    /// var count = BinaryTextEncoding.WriteDecodedUtf8("FBFF01"u8, BinaryTextFormat.HexUpper, ref writer);
    /// </code>
    /// </example>
    public static int WriteDecodedUtf8<TWriter>(
        ReadOnlySpan<byte> utf8Text,
        BinaryTextFormat format,
        ref TWriter writer
    )
        where TWriter : IBufferWriter<byte>, allows ref struct
    {
        if (writer is null)
        {
            throw new ArgumentNullException(nameof(writer));
        }

        ValidateFormat(format);

        using var owner = RentWidened(utf8Text, out var text);
        return DecodeTo(text, format, ref writer);
    }

    /// <summary>
    /// Encodes the bytes in the format, and returns the text as a string.
    /// </summary>
    /// <param name="bytes">The bytes to encode.</param>
    /// <param name="format">The text format, which is a defined <see cref="BinaryTextFormat"/> value.</param>
    /// <returns>The encoded text.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="format"/> is not a defined <see cref="BinaryTextFormat"/> value, or when
    /// <paramref name="bytes"/> is so long that its text would be longer than <see cref="int.MaxValue"/> characters.
    /// </exception>
    /// <remarks>
    /// Nothing zeroes the returned string, so use the method only for a public value, such as a thumbprint, a hash
    /// or an identifier. To encode a secret, use <c>RentEncoded</c>, <c>WriteEncoded</c> or <c>TryEncode</c>.
    /// </remarks>
    /// <example>
    /// <code>
    /// var hash = SHA256.HashData("data"u8);
    /// var thumbprint = BinaryTextEncoding.EncodeToString(hash, BinaryTextFormat.Base64UrlStrict);
    /// </code>
    /// </example>
    public static string EncodeToString(ReadOnlySpan<byte> bytes, BinaryTextFormat format)
    {
        ValidateFormat(format);
        ThrowIfTooLongToEncode(bytes.Length, format, nameof(bytes));

        return format switch
        {
            BinaryTextFormat.Base64 => Convert.ToBase64String(bytes),
            BinaryTextFormat.Base64Url or BinaryTextFormat.Base64UrlStrict =>
                Base64Url.EncodeToString(bytes),
            BinaryTextFormat.HexUpper => Convert.ToHexString(bytes),
            BinaryTextFormat.Base32 => EncodeBase32ToString(bytes),
            _ => Convert.ToHexStringLower(bytes),
        };
    }

    /// <summary>
    /// Encodes the bytes as Base32 text into a new string, which is the only buffer the text is written to.
    /// </summary>
    /// <param name="bytes">The bytes to encode, short enough that their text fits in a string.</param>
    /// <returns>The Base32 text of <paramref name="bytes"/>.</returns>
    private static string EncodeBase32ToString(ReadOnlySpan<byte> bytes)
    {
        var length = Base32Codec.GetEncodedLength(bytes.Length);
        return string.Create(length, bytes, static (text, state) =>
        {
            var written = Base32Codec.Encode(state, text);
            Debug.Assert(written == text.Length);
        });
    }

    /// <summary>
    /// Creates cryptographically strong random bytes of the given count, and returns their text in the format as a
    /// string.
    /// </summary>
    /// <param name="byteCount">The number of random bytes to create.</param>
    /// <param name="format">The text format, which is a defined <see cref="BinaryTextFormat"/> value.</param>
    /// <returns>
    /// The text of the random bytes, of the length <see cref="GetEncodedLength"/> gives for
    /// <paramref name="byteCount"/> and <paramref name="format"/>.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="byteCount"/> is negative or so large that the text would be longer than
    /// <see cref="int.MaxValue"/> characters, or when <paramref name="format"/> is not a defined
    /// <see cref="BinaryTextFormat"/> value.
    /// </exception>
    /// <remarks>
    /// The random bytes are made in a sensitive buffer from <see cref="BufferFactory"/>, which is zeroed before the
    /// method returns or throws. Nothing zeroes the returned string, so use the method only for text that is not a
    /// secret, such as a nonce or an identifier. For text that is itself a secret, use
    /// <c>CreateRandomSecret</c>, which never makes a string.
    /// </remarks>
    /// <example>
    /// <code>
    /// var nonce = BinaryTextEncoding.CreateRandomString(16, BinaryTextFormat.Base64Url);
    /// </code>
    /// </example>
    public static string CreateRandomString(int byteCount, BinaryTextFormat format)
    {
        ArgumentOutOfRangeException.ThrowIfNegative(byteCount);
        ValidateFormat(format);
        ThrowIfTooLongToEncode(byteCount, format, nameof(byteCount));

        using var owner = BufferFactory.RentRandom(
            byteCount,
            isSensitive: true,
            out Span<byte> bytes
        );
        return EncodeToString(bytes, format);
    }

    /// <summary>
    /// Creates cryptographically strong random bytes of the given count, and returns their text in the format as a
    /// <see cref="Secret{T}"/>, so text that is itself a secret never reaches a <see cref="string"/>.
    /// </summary>
    /// <param name="byteCount">The number of random bytes to create.</param>
    /// <param name="format">The text format, which is a defined <see cref="BinaryTextFormat"/> value.</param>
    /// <returns>
    /// A new <see cref="Secret{T}"/> that the caller must dispose, which holds the text of the random bytes, of the
    /// length <see cref="GetEncodedLength"/> gives for <paramref name="byteCount"/> and <paramref name="format"/>.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="byteCount"/> is negative or so large that the text would be longer than
    /// <see cref="int.MaxValue"/> characters, or when <paramref name="format"/> is not a defined
    /// <see cref="BinaryTextFormat"/> value.
    /// </exception>
    /// <remarks>
    /// The random bytes are made in a sensitive buffer from <see cref="BufferFactory"/>, which is zeroed before the
    /// method returns or throws. The text is encoded straight into the secret's sensitive buffer, which is zeroed
    /// when the secret is disposed, and into no other buffer.
    /// </remarks>
    /// <example>
    /// <code>
    /// using var token = BinaryTextEncoding.CreateRandomSecret(32, BinaryTextFormat.Base64Url);
    /// ReadOnlySpan&lt;char&gt; text = token.Reveal();
    /// </code>
    /// </example>
    public static Secret<char> CreateRandomSecret(int byteCount, BinaryTextFormat format)
    {
        var textPool = BufferFactory.ChoosePool<char>(isSensitive: true);
        return CreateRandomSecret(byteCount, format, textPool);
    }

    /// <summary>
    /// Creates cryptographically strong random bytes of the given count, and returns their text in the format as a
    /// <see cref="Secret{T}"/> whose buffer is rented from <paramref name="textPool"/>.
    /// </summary>
    /// <param name="byteCount">The number of random bytes to create.</param>
    /// <param name="format">The text format, which is a defined <see cref="BinaryTextFormat"/> value.</param>
    /// <param name="textPool">
    /// The pool the secret's buffer is rented from, which is the secure pool for every caller but a test.
    /// </param>
    /// <returns>A new <see cref="Secret{T}"/> that the caller must dispose, which holds the text.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="byteCount"/> is negative or so large that the text would be longer than
    /// <see cref="int.MaxValue"/> characters, or when <paramref name="format"/> is not a defined
    /// <see cref="BinaryTextFormat"/> value.
    /// </exception>
    /// <remarks>
    /// When renting or filling the secret's buffer throws, the buffer is disposed, and the random bytes are zeroed,
    /// before the exception leaves.
    /// </remarks>
    internal static Secret<char> CreateRandomSecret(
        int byteCount,
        BinaryTextFormat format,
        MemoryPool<char> textPool
    )
    {
        ArgumentOutOfRangeException.ThrowIfNegative(byteCount);
        ValidateFormat(format);
        ThrowIfTooLongToEncode(byteCount, format, nameof(byteCount));

        var length = GetEncodedLengthCore(byteCount, format);
        using var bytesOwner = BufferFactory.RentRandom(
            byteCount,
            isSensitive: true,
            out Span<byte> bytes
        );
        var textOwner = textPool.Rent(length);
        try
        {
            var text = textOwner.Memory[..length];
            Encode(bytes, format, text.Span);
            return new Secret<char>(textOwner, text);
        }
        catch
        {
            textOwner.Dispose();
            throw;
        }
    }

    /// <summary>
    /// Creates cryptographically strong random bytes of the given count, and writes their text in the format into the
    /// caller's span, when the span is long enough.
    /// </summary>
    /// <param name="byteCount">The number of random bytes to create.</param>
    /// <param name="format">The text format, which is a defined <see cref="BinaryTextFormat"/> value.</param>
    /// <param name="destination">The span that receives the text.</param>
    /// <param name="charsWritten">
    /// The number of characters written to <paramref name="destination"/>, which is the length
    /// <see cref="GetEncodedLength"/> gives for <paramref name="byteCount"/> and <paramref name="format"/>, or 0 when
    /// the method returns <see langword="false"/>.
    /// </param>
    /// <returns>
    /// <see langword="true"/> when the text fits in <paramref name="destination"/>; otherwise,
    /// <see langword="false"/>, and <paramref name="destination"/> is left as it was.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="byteCount"/> is negative or so large that the text would be longer than
    /// <see cref="int.MaxValue"/> characters, or when <paramref name="format"/> is not a defined
    /// <see cref="BinaryTextFormat"/> value. <paramref name="destination"/> is left as it was.
    /// </exception>
    /// <remarks>
    /// The random bytes are made in a sensitive buffer from <see cref="BufferFactory"/>, which is zeroed before the
    /// method returns or throws. When <paramref name="destination"/> is too short, no random bytes are made. The
    /// caller owns <paramref name="destination"/>, and zeroes it when the text is a secret.
    /// </remarks>
    /// <example>
    /// <code>
    /// Span&lt;char&gt; text = stackalloc char[43];
    /// using var lifetime = text.GetSecureLifetime();
    /// var success = BinaryTextEncoding.TryCreateRandom(32, BinaryTextFormat.Base64Url, text, out var count);
    /// </code>
    /// </example>
    public static bool TryCreateRandom(
        int byteCount,
        BinaryTextFormat format,
        Span<char> destination,
        out int charsWritten
    )
    {
        ArgumentOutOfRangeException.ThrowIfNegative(byteCount);
        ValidateFormat(format);
        ThrowIfTooLongToEncode(byteCount, format, nameof(byteCount));

        var length = GetEncodedLengthCore(byteCount, format);
        if (destination.Length < length)
        {
            charsWritten = 0;
            return false;
        }

        using var owner = BufferFactory.RentRandom(
            byteCount,
            isSensitive: true,
            out Span<byte> bytes
        );
        charsWritten = Encode(bytes, format, destination[..length]);
        return true;
    }

    /// <summary>
    /// Creates cryptographically strong random bytes of the given count, and writes their text in the format into the
    /// caller's span as UTF-8, when the span is long enough.
    /// </summary>
    /// <param name="byteCount">The number of random bytes to create.</param>
    /// <param name="format">The text format, which is a defined <see cref="BinaryTextFormat"/> value.</param>
    /// <param name="utf8Destination">The span that receives the UTF-8 bytes of the text.</param>
    /// <param name="bytesWritten">
    /// The number of bytes written to <paramref name="utf8Destination"/>, which is the length
    /// <see cref="GetEncodedLength"/> gives for <paramref name="byteCount"/> and <paramref name="format"/>, or 0 when
    /// the method returns <see langword="false"/>.
    /// </param>
    /// <returns>
    /// <see langword="true"/> when the text fits in <paramref name="utf8Destination"/>; otherwise,
    /// <see langword="false"/>, and <paramref name="utf8Destination"/> is left as it was.
    /// </returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="byteCount"/> is negative or so large that the text would be longer than
    /// <see cref="int.MaxValue"/> characters, or when <paramref name="format"/> is not a defined
    /// <see cref="BinaryTextFormat"/> value. <paramref name="utf8Destination"/> is left as it was.
    /// </exception>
    /// <remarks>
    /// The random bytes are made in a sensitive buffer from <see cref="BufferFactory"/>, which is zeroed before the
    /// method returns or throws. When <paramref name="utf8Destination"/> is too short, no random bytes are made. The
    /// caller owns <paramref name="utf8Destination"/>, and zeroes it when the text is a secret.
    /// </remarks>
    /// <example>
    /// <code>
    /// Span&lt;byte&gt; utf8 = stackalloc byte[43];
    /// using var lifetime = utf8.GetSecureLifetime();
    /// var success = BinaryTextEncoding.TryCreateRandomUtf8(32, BinaryTextFormat.Base64Url, utf8, out var count);
    /// </code>
    /// </example>
    public static bool TryCreateRandomUtf8(
        int byteCount,
        BinaryTextFormat format,
        Span<byte> utf8Destination,
        out int bytesWritten
    )
    {
        ArgumentOutOfRangeException.ThrowIfNegative(byteCount);
        ValidateFormat(format);
        ThrowIfTooLongToEncode(byteCount, format, nameof(byteCount));

        var length = GetEncodedLengthCore(byteCount, format);
        if (utf8Destination.Length < length)
        {
            bytesWritten = 0;
            return false;
        }

        using var owner = BufferFactory.RentRandom(
            byteCount,
            isSensitive: true,
            out Span<byte> bytes
        );
        bytesWritten = EncodeUtf8(bytes, format, utf8Destination[..length]);
        return true;
    }

    /// <summary>
    /// Decodes the text in the format, and returns the bytes as an array.
    /// </summary>
    /// <param name="text">The text to decode.</param>
    /// <param name="format">The text format, which is a defined <see cref="BinaryTextFormat"/> value.</param>
    /// <returns>The decoded bytes.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="format"/> is not a defined <see cref="BinaryTextFormat"/> value.
    /// </exception>
    /// <exception cref="FormatException">
    /// Thrown when <paramref name="text"/> is not valid in <paramref name="format"/>.
    /// </exception>
    /// <remarks>
    /// Nothing zeroes the returned array, so use the method only for a public value, such as a thumbprint, a hash
    /// or an identifier. To decode a secret, use <c>RentDecoded</c>, <c>WriteDecoded</c> or <c>TryDecode</c>.
    /// </remarks>
    /// <example>
    /// <code>
    /// byte[] hash = BinaryTextEncoding.DecodeToArray("fbff01", BinaryTextFormat.HexLower);
    /// </code>
    /// </example>
    public static byte[] DecodeToArray(ReadOnlySpan<char> text, BinaryTextFormat format)
    {
        ValidateFormat(format);

        if (!TryValidate(text, format, out var decodedLength))
        {
            var isOutsideAlphabet =
                format is BinaryTextFormat.Base64UrlStrict
                && text.ContainsAnyExcept(Base64UrlAlphabet);
            throw CreateInvalidTextException(format, isOutsideAlphabet);
        }

        var bytes = new byte[decodedLength];
        DecodeToFit(text, format, bytes);
        return bytes;
    }

    /// <summary>
    /// Throws when <paramref name="format"/> is not a defined <see cref="BinaryTextFormat"/> value, so that nothing is rented for it.
    /// </summary>
    /// <param name="format">The format to validate.</param>
    /// <exception cref="ArgumentOutOfRangeException">Thrown when <paramref name="format"/> is not a defined <see cref="BinaryTextFormat"/> value.</exception>
    private static void ValidateFormat(BinaryTextFormat format)
    {
        if (!Enum.IsDefined(format))
            throw new ArgumentOutOfRangeException(
                nameof(format),
                format,
                "The format is not a BinaryTextFormat value."
            );
    }

    /// <summary>
    /// Determines whether the text is valid in the format, and how many bytes it decodes to.
    /// </summary>
    /// <param name="text">The text to check.</param>
    /// <param name="format">
    /// The text format, which is a defined <see cref="BinaryTextFormat"/> value.
    /// The method reads every value it has no arm for as hexadecimal.
    /// </param>
    /// <param name="decodedLength">The number of bytes the text decodes to when it is valid.</param>
    /// <returns><see langword="true"/> when the text is valid in the format; otherwise, <see langword="false"/>.</returns>
    private static bool TryValidate(
        ReadOnlySpan<char> text,
        BinaryTextFormat format,
        out int decodedLength
    )
    {
        switch (format)
        {
            case BinaryTextFormat.Base64:
                return TryValidateBase64(text, out decodedLength);

            case BinaryTextFormat.Base64Url:
                return Base64Url.IsValid(text, out decodedLength);

            case BinaryTextFormat.Base64UrlStrict:
                if (text.ContainsAnyExcept(Base64UrlAlphabet))
                {
                    decodedLength = 0;
                    return false;
                }
                return Base64Url.IsValid(text, out decodedLength);

            case BinaryTextFormat.Base32:
                return Base32Codec.IsValid(text, out decodedLength);

            default:
                decodedLength = text.Length / 2;
                return text.Length % 2 == 0 && !text.ContainsAnyExcept(HexDigits);
        }
    }

    /// <summary>
    /// Determines whether the UTF-8 text is valid in the format, and how many bytes it decodes to.
    /// </summary>
    /// <param name="utf8Text">The UTF-8 bytes of the text to check.</param>
    /// <param name="format">
    /// The text format, which is a defined <see cref="BinaryTextFormat"/> value.
    /// The method reads every value it has no arm for as hexadecimal.
    /// </param>
    /// <param name="decodedLength">The number of bytes the text decodes to when it is valid.</param>
    /// <returns><see langword="true"/> when the text is valid in the format; otherwise, <see langword="false"/>.</returns>
    private static bool TryValidateUtf8(
        ReadOnlySpan<byte> utf8Text,
        BinaryTextFormat format,
        out int decodedLength
    )
    {
        switch (format)
        {
            case BinaryTextFormat.Base64:
                return TryValidateBase64(utf8Text, out decodedLength);

            case BinaryTextFormat.Base64Url:
                return Base64Url.IsValid(utf8Text, out decodedLength);

            case BinaryTextFormat.Base64UrlStrict:
                if (utf8Text.ContainsAnyExcept(Base64UrlAlphabetUtf8))
                {
                    decodedLength = 0;
                    return false;
                }
                return Base64Url.IsValid(utf8Text, out decodedLength);

            case BinaryTextFormat.Base32:
                return Base32Codec.IsValid(utf8Text, out decodedLength);

            default:
                decodedLength = utf8Text.Length / 2;
                return utf8Text.Length % 2 == 0 && !utf8Text.ContainsAnyExcept(HexDigitsUtf8);
        }
    }

    /// <summary>
    /// Determines whether the text is valid Base64 by the rules of <see cref="Convert.TryFromBase64Chars"/>, and how many
    /// bytes it decodes to.
    /// </summary>
    /// <typeparam name="T">The type of an element of the text, which is <see cref="char"/> or <see cref="byte"/>.</typeparam>
    /// <param name="text">The text to check.</param>
    /// <param name="decodedLength">The number of bytes the text decodes to when it is valid.</param>
    /// <returns><see langword="true"/> when the text is valid Base64; otherwise, <see langword="false"/>.</returns>
    private static bool TryValidateBase64<T>(ReadOnlySpan<T> text, out int decodedLength)
        where T : unmanaged, IBinaryInteger<T>
    {
        var count = 0;
        var padding = 0;

        foreach (var element in text)
        {
            int c = int.CreateTruncating(element);
            switch (c)
            {
                case ' ':
                case '\t':
                case '\r':
                case '\n':
                    continue;

                case '=':
                    padding++;
                    count++;
                    continue;
            }

            var isAlphabet =
                c
                is (>= 'A' and <= 'Z')
                    or (>= 'a' and <= 'z')
                    or (>= '0' and <= '9')
                    or '+'
                    or '/';
            if (padding > 0 || !isAlphabet)
            {
                decodedLength = 0;
                return false;
            }

            count++;
        }

        if (count % 4 != 0 || padding > 2)
        {
            decodedLength = 0;
            return false;
        }

        decodedLength = count / 4 * 3 - padding;
        return true;
    }

    /// <summary>
    /// Creates the exception that decoding invalid text in the format throws.
    /// </summary>
    /// <param name="format">
    /// The text format, which is a defined <see cref="BinaryTextFormat"/> value.
    /// The method reads every value it has no arm for as hexadecimal.
    /// </param>
    /// <param name="isOutsideBase64UrlAlphabet">
    /// <see langword="true"/> when the text has a character outside the Base64url alphabet, which decides the message
    /// for <see cref="BinaryTextFormat.Base64UrlStrict"/>.
    /// </param>
    /// <returns>The <see cref="FormatException"/> with the message of the format.</returns>
    private static FormatException CreateInvalidTextException(
        BinaryTextFormat format,
        bool isOutsideBase64UrlAlphabet
    ) =>
        format switch
        {
            BinaryTextFormat.Base64 => new FormatException(InvalidBase64Message),
            BinaryTextFormat.Base64Url => new FormatException(InvalidBase64UrlMessage),
            BinaryTextFormat.Base64UrlStrict => new FormatException(
                isOutsideBase64UrlAlphabet
                    ? StrictBase64UrlAlphabetMessage
                    : StrictBase64UrlLengthMessage
            ),
            BinaryTextFormat.Base32 => new FormatException(InvalidBase32Message),
            _ => new FormatException(InvalidHexMessage),
        };

    /// <summary>
    /// Decodes valid text into <paramref name="destination"/>, which is at least as long as the decoded bytes.
    /// </summary>
    /// <param name="text">The valid text to decode.</param>
    /// <param name="format">
    /// The text format, which is a defined <see cref="BinaryTextFormat"/> value.
    /// The method reads every value it has no arm for as hexadecimal.
    /// </param>
    /// <param name="destination">The buffer that receives the decoded bytes.</param>
    /// <returns>The number of bytes written to <paramref name="destination"/>.</returns>
    private static int DecodeToFit(
        ReadOnlySpan<char> text,
        BinaryTextFormat format,
        Span<byte> destination
    )
    {
        var maxLength = GetMaxDecodedLengthCore(text.Length, format);
        if (destination.Length >= maxLength)
            return Decode(text, format, destination[..maxLength]);

        using var owner = BufferFactory.Rent(maxLength, isSensitive: true, out Span<byte> scratch);
        var written = Decode(text, format, scratch);
        scratch[..written].CopyTo(destination);
        return written;
    }

    /// <summary>
    /// Encodes the bytes into a span that <paramref name="writer"/> hands out, and advances the writer by the
    /// encoded length.
    /// </summary>
    /// <typeparam name="TWriter">The type of the writer, which may be a ref struct.</typeparam>
    /// <param name="bytes">The bytes to encode.</param>
    /// <param name="format">The text format, which is a defined <see cref="BinaryTextFormat"/> value.</param>
    /// <param name="writer">The writer that receives the encoded text.</param>
    /// <returns>The number of characters written to <paramref name="writer"/>.</returns>
    private static int EncodeTo<TWriter>(
        ReadOnlySpan<byte> bytes,
        BinaryTextFormat format,
        ref TWriter writer
    )
        where TWriter : IBufferWriter<char>, allows ref struct
    {
        var length = GetEncodedLengthCore(bytes.Length, format);
        var destination = writer.GetSpan(length)[..length];
        var written = Encode(bytes, format, destination);
        writer.Advance(written);
        return written;
    }

    /// <summary>
    /// Encodes the bytes as UTF-8 text into a span that <paramref name="writer"/> hands out, and advances the writer
    /// by the encoded length.
    /// </summary>
    /// <typeparam name="TWriter">The type of the writer, which may be a ref struct.</typeparam>
    /// <param name="bytes">The bytes to encode.</param>
    /// <param name="format">The text format, which is a defined <see cref="BinaryTextFormat"/> value.</param>
    /// <param name="writer">The writer that receives the encoded UTF-8 text.</param>
    /// <returns>The number of bytes written to <paramref name="writer"/>.</returns>
    private static int EncodeUtf8To<TWriter>(
        ReadOnlySpan<byte> bytes,
        BinaryTextFormat format,
        ref TWriter writer
    )
        where TWriter : IBufferWriter<byte>, allows ref struct
    {
        var length = GetEncodedLengthCore(bytes.Length, format);
        var destination = writer.GetSpan(length)[..length];
        var written = EncodeUtf8(bytes, format, destination);
        writer.Advance(written);
        return written;
    }

    /// <summary>
    /// Decodes the text into a span that <paramref name="writer"/> hands out, and advances the writer by the
    /// decoded length.
    /// </summary>
    /// <typeparam name="TWriter">The type of the writer, which may be a ref struct.</typeparam>
    /// <param name="text">The text to decode.</param>
    /// <param name="format">The text format, which is a defined <see cref="BinaryTextFormat"/> value.</param>
    /// <param name="writer">The writer that receives the decoded bytes.</param>
    /// <returns>The number of bytes written to <paramref name="writer"/>.</returns>
    /// <exception cref="FormatException">
    /// Thrown when <paramref name="text"/> is not valid in the given format.
    /// The whole span the writer handed out is zeroed, and the writer is not advanced.
    /// </exception>
    private static int DecodeTo<TWriter>(
        ReadOnlySpan<char> text,
        BinaryTextFormat format,
        ref TWriter writer
    )
        where TWriter : IBufferWriter<byte>, allows ref struct
    {
        var maxLength = GetMaxDecodedLengthCore(text.Length, format);
        var span = writer.GetSpan(maxLength);
        int written;
        try
        {
            written = Decode(text, format, span[..maxLength]);
        }
        catch
        {
            CryptographicOperations.ZeroMemory(span);
            throw;
        }

        writer.Advance(written);
        return written;
    }

    /// <summary>
    /// Gets the largest number of bytes that text of the given length decodes to in the format.
    /// </summary>
    /// <param name="textLength">The number of characters in the text.</param>
    /// <param name="format">
    /// The text format, which is a defined <see cref="BinaryTextFormat"/> value.
    /// The switch reads every value it has no arm for as hexadecimal.
    /// </param>
    /// <returns>The size of the buffer to rent for decoding.</returns>
    private static int GetMaxDecodedLengthCore(int textLength, BinaryTextFormat format) =>
        format switch
        {
            BinaryTextFormat.Base64 => Base64.GetMaxDecodedFromUtf8Length(textLength),
            BinaryTextFormat.Base64Url or BinaryTextFormat.Base64UrlStrict =>
                Base64Url.GetMaxDecodedLength(textLength),
            BinaryTextFormat.Base32 => Base32Codec.GetMaxDecodedLength(textLength),
            _ => textLength / 2,
        };

    /// <summary>
    /// Decodes the text into <paramref name="destination"/>.
    /// </summary>
    /// <param name="text">The text to decode.</param>
    /// <param name="format">
    /// The text format, which is a defined <see cref="BinaryTextFormat"/> value.
    /// The switch reads every value it has no arm for as hexadecimal.
    /// </param>
    /// <param name="destination">The buffer that receives the decoded bytes.</param>
    /// <returns>The number of bytes written to <paramref name="destination"/>.</returns>
    /// <exception cref="FormatException">Thrown when <paramref name="text"/> is not valid in the given format.</exception>
    private static int Decode(
        ReadOnlySpan<char> text,
        BinaryTextFormat format,
        Span<byte> destination
    )
    {
        switch (format)
        {
            case BinaryTextFormat.Base64:
                if (!Convert.TryFromBase64Chars(text, destination, out var base64Written))
                    throw new FormatException(InvalidBase64Message);
                return base64Written;

            case BinaryTextFormat.Base64Url:
                var lenientStatus = Base64Url.DecodeFromChars(
                    text,
                    destination,
                    out _,
                    out var lenientWritten,
                    isFinalBlock: true
                );
                if (lenientStatus != OperationStatus.Done)
                    throw new FormatException(InvalidBase64UrlMessage);
                return lenientWritten;

            case BinaryTextFormat.Base64UrlStrict:
                if (text.ContainsAnyExcept(Base64UrlAlphabet))
                    throw new FormatException(StrictBase64UrlAlphabetMessage);
                var strictStatus = Base64Url.DecodeFromChars(
                    text,
                    destination,
                    out _,
                    out var strictWritten,
                    isFinalBlock: true
                );
                if (strictStatus != OperationStatus.Done)
                    throw new FormatException(StrictBase64UrlLengthMessage);
                return strictWritten;

            case BinaryTextFormat.Base32:
                if (!Base32Codec.TryDecode(text, destination, out var base32Written))
                    throw new FormatException(InvalidBase32Message);
                return base32Written;

            default:
                var status = Convert.FromHexString(text, destination, out _, out var hexWritten);
                if (status != OperationStatus.Done)
                    throw new FormatException(InvalidHexMessage);
                return hexWritten;
        }
    }

    /// <summary>
    /// Gets the number of characters that bytes of the given length encode to in the format.
    /// </summary>
    /// <param name="byteLength">The number of bytes to encode.</param>
    /// <param name="format">
    /// The text format, which is a defined <see cref="BinaryTextFormat"/> value.
    /// The switch reads every value it has no arm for as hexadecimal.
    /// </param>
    /// <returns>The size of the buffer to rent for encoding.</returns>
    private static int GetEncodedLengthCore(int byteLength, BinaryTextFormat format) =>
        format switch
        {
            BinaryTextFormat.Base64 => Base64.GetMaxEncodedToUtf8Length(byteLength),
            BinaryTextFormat.Base64Url or BinaryTextFormat.Base64UrlStrict =>
                Base64Url.GetEncodedLength(byteLength),
            BinaryTextFormat.Base32 => Base32Codec.GetEncodedLength(byteLength),
            _ => checked(byteLength * 2),
        };

    /// <summary>
    /// Throws when bytes of the given count encode to text longer than <see cref="int.MaxValue"/> characters.
    /// </summary>
    /// <param name="byteCount">The number of bytes to encode.</param>
    /// <param name="format">The text format, which is a defined <see cref="BinaryTextFormat"/> value.</param>
    /// <param name="paramName">The name of the argument that holds the byte count.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when the text of <paramref name="byteCount"/> bytes would be longer than <see cref="int.MaxValue"/>
    /// characters.
    /// </exception>
    private static void ThrowIfTooLongToEncode(
        long byteCount,
        BinaryTextFormat format,
        string paramName
    )
    {
        long maxByteCount = format switch
        {
            BinaryTextFormat.HexUpper or BinaryTextFormat.HexLower => MaxHexByteCount,
            BinaryTextFormat.Base32 => Base32Codec.MaxByteCount,
            _ => MaxBase64ByteCount,
        };
        ArgumentOutOfRangeException.ThrowIfGreaterThan(byteCount, maxByteCount, paramName);
    }

    /// <summary>
    /// Encodes the bytes into <paramref name="destination"/>.
    /// </summary>
    /// <param name="bytes">The bytes to encode.</param>
    /// <param name="format">
    /// The text format, which is a defined <see cref="BinaryTextFormat"/> value.
    /// The switch reads every value it has no arm for as lowercase hexadecimal.
    /// </param>
    /// <param name="destination">The buffer that receives the encoded text.</param>
    /// <returns>The number of characters written to <paramref name="destination"/>.</returns>
    private static int Encode(
        ReadOnlySpan<byte> bytes,
        BinaryTextFormat format,
        Span<char> destination
    )
    {
        switch (format)
        {
            case BinaryTextFormat.Base64:
                var base64Success = Convert.TryToBase64Chars(
                    bytes,
                    destination,
                    out var base64Written
                );
                Debug.Assert(base64Success);
                return base64Written;

            case BinaryTextFormat.Base64Url:
            case BinaryTextFormat.Base64UrlStrict:
                return Base64Url.EncodeToChars(bytes, destination);

            case BinaryTextFormat.Base32:
                return Base32Codec.Encode(bytes, destination);

            case BinaryTextFormat.HexUpper:
                var upperSuccess = Convert.TryToHexString(bytes, destination, out var upperWritten);
                Debug.Assert(upperSuccess);
                return upperWritten;

            default:
                var lowerSuccess = Convert.TryToHexStringLower(
                    bytes,
                    destination,
                    out var lowerWritten
                );
                Debug.Assert(lowerSuccess);
                return lowerWritten;
        }
    }

    /// <summary>
    /// Encodes the bytes into the UTF-8 bytes of the text in <paramref name="utf8Destination"/>.
    /// </summary>
    /// <param name="bytes">The bytes to encode.</param>
    /// <param name="format">
    /// The text format, which is a defined <see cref="BinaryTextFormat"/> value.
    /// The switch reads every value it has no arm for as lowercase hexadecimal.
    /// </param>
    /// <param name="utf8Destination">The buffer that receives the UTF-8 bytes of the encoded text.</param>
    /// <returns>The number of bytes written to <paramref name="utf8Destination"/>.</returns>
    private static int EncodeUtf8(
        ReadOnlySpan<byte> bytes,
        BinaryTextFormat format,
        Span<byte> utf8Destination
    )
    {
        switch (format)
        {
            case BinaryTextFormat.Base64:
                var status = Base64.EncodeToUtf8(bytes, utf8Destination, out _, out var written);
                Debug.Assert(status == OperationStatus.Done);
                return written;

            case BinaryTextFormat.Base64Url:
            case BinaryTextFormat.Base64UrlStrict:
                return Base64Url.EncodeToUtf8(bytes, utf8Destination);

            case BinaryTextFormat.Base32:
                return Base32Codec.Encode(bytes, utf8Destination);

            case BinaryTextFormat.HexUpper:
                var upperSuccess = Convert.TryToHexString(
                    bytes,
                    utf8Destination,
                    out var upperWritten
                );
                Debug.Assert(upperSuccess);
                return upperWritten;

            default:
                var lowerSuccess = Convert.TryToHexStringLower(
                    bytes,
                    utf8Destination,
                    out var lowerWritten
                );
                Debug.Assert(lowerSuccess);
                return lowerWritten;
        }
    }

    /// <summary>
    /// Copies UTF-8 text into a rented sensitive buffer of characters, widening each byte to a character.
    /// </summary>
    /// <param name="utf8Text">The UTF-8 bytes of the text.</param>
    /// <param name="text">The read-only span of the rented buffer that holds the characters.</param>
    /// <returns>The owner of the rented buffer, which zeroes it when disposed.</returns>
    private static IMemoryOwner<char> RentWidened(
        ReadOnlySpan<byte> utf8Text,
        out ReadOnlySpan<char> text
    )
    {
        var owner = BufferFactory.Rent(utf8Text.Length, isSensitive: true, out Span<char> buffer);
        for (var i = 0; i < utf8Text.Length; i++)
            buffer[i] = (char)utf8Text[i];
        text = buffer;
        return owner;
    }
}
