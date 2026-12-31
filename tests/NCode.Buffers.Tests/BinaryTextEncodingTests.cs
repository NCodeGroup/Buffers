// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Buffers;
using System.Runtime.CompilerServices;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;

namespace NCode.Buffers.Tests;

// The tests that read the shared secure pool's queue must not run beside other tests that rent from the pool.
[CollectionDefinition(nameof(BinaryTextEncodingTests), DisableParallelization = true)]
[Collection(nameof(BinaryTextEncodingTests))]
public class BinaryTextEncodingTests
{
    public static TheoryData<BinaryTextFormat, int> FormatsAndLengths
    {
        get
        {
            var data = new TheoryData<BinaryTextFormat, int>();
            foreach (var format in Enum.GetValues<BinaryTextFormat>())
            {
                foreach (var length in new[] { 0, 1, 2, 3, 64 })
                {
                    data.Add(format, length);
                }
            }

            return data;
        }
    }

    public static TheoryData<BinaryTextFormat> Formats
    {
        get
        {
            var data = new TheoryData<BinaryTextFormat>();
            foreach (var format in Enum.GetValues<BinaryTextFormat>())
            {
                data.Add(format);
            }

            return data;
        }
    }

    private static (
        string Text,
        BinaryTextFormat Format,
        string Message
    )[] InvalidTextCases { get; } =
    [
        ("+/8*", BinaryTextFormat.Base64, BinaryTextEncoding.InvalidBase64Message),
        ("AQ==AQ==", BinaryTextFormat.Base64, BinaryTextEncoding.InvalidBase64Message),
        ("A===", BinaryTextFormat.Base64, BinaryTextEncoding.InvalidBase64Message),
        ("AQ=", BinaryTextFormat.Base64, BinaryTextEncoding.InvalidBase64Message),
        ("QUJD\u00e9", BinaryTextFormat.Base64, BinaryTextEncoding.InvalidBase64Message),
        ("-_8*", BinaryTextFormat.Base64Url, BinaryTextEncoding.InvalidBase64UrlMessage),
        ("A", BinaryTextFormat.Base64Url, BinaryTextEncoding.InvalidBase64UrlMessage),
        (
            "AA==",
            BinaryTextFormat.Base64UrlStrict,
            BinaryTextEncoding.StrictBase64UrlAlphabetMessage
        ),
        (
            "A A",
            BinaryTextFormat.Base64UrlStrict,
            BinaryTextEncoding.StrictBase64UrlAlphabetMessage
        ),
        (
            "+/8B",
            BinaryTextFormat.Base64UrlStrict,
            BinaryTextEncoding.StrictBase64UrlAlphabetMessage
        ),
        (
            "-_8\u00e9",
            BinaryTextFormat.Base64UrlStrict,
            BinaryTextEncoding.StrictBase64UrlAlphabetMessage
        ),
        ("AR", BinaryTextFormat.Base64UrlStrict, BinaryTextEncoding.StrictBase64UrlLengthMessage),
        (
            "AAAAA",
            BinaryTextFormat.Base64UrlStrict,
            BinaryTextEncoding.StrictBase64UrlLengthMessage
        ),
        ("FBF", BinaryTextFormat.HexUpper, BinaryTextEncoding.InvalidHexMessage),
        ("ZZ", BinaryTextFormat.HexLower, BinaryTextEncoding.InvalidHexMessage),
        ("4141ZZ", BinaryTextFormat.HexUpper, BinaryTextEncoding.InvalidHexMessage),
        ("FB  FF", BinaryTextFormat.HexLower, BinaryTextEncoding.InvalidHexMessage),
        ("MZXW6YQ=", BinaryTextFormat.Base32, BinaryTextEncoding.InvalidBase32Message),
        ("MZXW 6YQ", BinaryTextFormat.Base32, BinaryTextEncoding.InvalidBase32Message),
        ("MZ1Q", BinaryTextFormat.Base32, BinaryTextEncoding.InvalidBase32Message),
        ("MZX", BinaryTextFormat.Base32, BinaryTextEncoding.InvalidBase32Message),
        ("MZXR", BinaryTextFormat.Base32, BinaryTextEncoding.InvalidBase32Message),
    ];

    public static TheoryData<string, BinaryTextFormat, string> InvalidTextsAndMessages
    {
        get
        {
            var data = new TheoryData<string, BinaryTextFormat, string>();
            foreach (var (text, format, message) in InvalidTextCases)
            {
                data.Add(text, format, message);
            }

            return data;
        }
    }

    public static TheoryData<string, BinaryTextFormat> InvalidTexts
    {
        get
        {
            var data = new TheoryData<string, BinaryTextFormat>();
            foreach (var (text, format, _) in InvalidTextCases)
            {
                data.Add(text, format);
            }

            return data;
        }
    }

    public static TheoryData<string, BinaryTextFormat> LenientTexts =>
        new()
        {
            { "+z/=", BinaryTextFormat.Base64 },
            { "AQ ID\n", BinaryTextFormat.Base64 },
            { "AQ==\t", BinaryTextFormat.Base64 },
            { "AQ==", BinaryTextFormat.Base64Url },
            { " AQ ID ", BinaryTextFormat.Base64Url },
            { "gA=", BinaryTextFormat.Base64Url },
            { "  ", BinaryTextFormat.Base64Url },
            { "fbFF01", BinaryTextFormat.HexUpper },
            { "FBff01", BinaryTextFormat.HexLower },
            { "mzxw6ytboi", BinaryTextFormat.Base32 },
        };

    private static List<string> TextsUpToFourCharacters()
    {
        const string characters = "ABQw+/-_= \n\u00e9";

        List<string> texts = [string.Empty];
        var lengthStart = 0;
        for (var length = 1; length <= 4; length++)
        {
            var lengthEnd = texts.Count;
            for (var i = lengthStart; i < lengthEnd; i++)
            {
                foreach (var character in characters)
                {
                    texts.Add(texts[i] + character);
                }
            }

            lengthStart = lengthEnd;
        }

        return texts;
    }

    private static bool RentDecodedAccepts(string text, BinaryTextFormat format)
    {
        try
        {
            using var owner = BinaryTextEncoding.RentDecoded(
                text,
                format,
                isSensitive: false,
                out Span<byte> _
            );

            return true;
        }
        catch (FormatException)
        {
            return false;
        }
    }

    private static int TooLongToEncode(BinaryTextFormat format) =>
        format switch
        {
            BinaryTextFormat.HexUpper or BinaryTextFormat.HexLower => (int.MaxValue / 2) + 1,
            BinaryTextFormat.Base32 => 1_342_177_280,
            _ => 1_610_612_734,
        };

    private static ReadOnlySequence<T> CreateSequence<T>(params ReadOnlyMemory<T>[] segments)
    {
        var first = new MemorySegment<T>(segments[0]);
        var last = first;
        for (var i = 1; i < segments.Length; i++)
        {
            last = last.Append(segments[i]);
        }

        return new ReadOnlySequence<T>(first, 0, last, last.Memory.Length);
    }

    private static ReadOnlySequence<T> CreateOneElementSegments<T>(T[] values)
    {
        if (values.Length == 0)
        {
            return ReadOnlySequence<T>.Empty;
        }

        var segments = new ReadOnlyMemory<T>[values.Length];
        for (var i = 0; i < values.Length; i++)
        {
            segments[i] = values.AsMemory(i, 1);
        }

        return CreateSequence(segments);
    }

    #region RentDecoded Tests

    [Theory]
    [InlineData("+/8B", BinaryTextFormat.Base64)]
    [InlineData("-_8B", BinaryTextFormat.Base64Url)]
    [InlineData("-_8B", BinaryTextFormat.Base64UrlStrict)]
    [InlineData("FBFF01", BinaryTextFormat.HexUpper)]
    [InlineData("fbff01", BinaryTextFormat.HexLower)]
    public void RentDecoded_KnownText_ReturnsTheExactBytes(string text, BinaryTextFormat format)
    {
        using var owner = BinaryTextEncoding.RentDecoded(
            text,
            format,
            isSensitive: false,
            out Span<byte> bytes
        );

        var actual = bytes.ToArray();

        Assert.Equal<byte>([0xFB, 0xFF, 0x01], actual);
    }

    [Fact]
    public void RentDecoded_WithMemory_ReturnsTheExactBytes()
    {
        const string text = "+/8B";

        using var owner = BinaryTextEncoding.RentDecoded(
            text,
            BinaryTextFormat.Base64,
            isSensitive: false,
            out Memory<byte> bytes
        );

        var actual = bytes.Span.ToArray();

        Assert.Equal<byte>([0xFB, 0xFF, 0x01], actual);
    }

    [Theory]
    [InlineData("", "")]
    [InlineData("AA", "00")]
    [InlineData("AQ", "01")]
    [InlineData("AAE", "0001")]
    [InlineData("QUJD", "414243")]
    [InlineData("-_8B", "FBFF01")]
    public void RentDecoded_Base64UrlStrictCanonicalText_ReturnsTheBytes(
        string text,
        string expectedHex
    )
    {
        using var owner = BinaryTextEncoding.RentDecoded(
            text,
            BinaryTextFormat.Base64UrlStrict,
            isSensitive: false,
            out Span<byte> bytes
        );

        var expected = Convert.FromHexString(expectedHex);
        var actual = bytes.ToArray();

        Assert.Equal<byte>(expected, actual);
    }

    [Theory]
    [InlineData("AA==")]
    [InlineData("AAA=")]
    [InlineData("AA=")]
    [InlineData("A A")]
    [InlineData(" AA")]
    [InlineData("AA\n")]
    [InlineData("+/8B")]
    public void RentDecoded_Base64UrlStrictTextOutsideTheAlphabet_ThrowsTheAlphabetMessage(
        string text
    )
    {
        var exception = Assert.Throws<FormatException>(() =>
        {
            using var owner = BinaryTextEncoding.RentDecoded(
                text,
                BinaryTextFormat.Base64UrlStrict,
                isSensitive: false,
                out Span<byte> _
            );
        });

        Assert.Equal(BinaryTextEncoding.StrictBase64UrlAlphabetMessage, exception.Message);
    }

    [Theory]
    [InlineData("AR")]
    [InlineData("AAB")]
    [InlineData("A")]
    [InlineData("AAAAA")]
    public void RentDecoded_Base64UrlStrictTextWithBitsOrACharacterOver_ThrowsTheLengthMessage(
        string text
    )
    {
        var exception = Assert.Throws<FormatException>(() =>
        {
            using var owner = BinaryTextEncoding.RentDecoded(
                text,
                BinaryTextFormat.Base64UrlStrict,
                isSensitive: false,
                out Span<byte> _
            );
        });

        Assert.Equal(BinaryTextEncoding.StrictBase64UrlLengthMessage, exception.Message);
    }

    [Theory]
    [InlineData("AA==")]
    [InlineData("AA=")]
    [InlineData("A A")]
    [InlineData("AA\n")]
    public void RentDecoded_Base64UrlPaddedOrSpacedText_Decodes(string text)
    {
        using var owner = BinaryTextEncoding.RentDecoded(
            text,
            BinaryTextFormat.Base64Url,
            isSensitive: false,
            out Span<byte> bytes
        );

        var actual = bytes.ToArray();

        Assert.Equal<byte>([0x00], actual);
    }

    [Fact]
    public void RentDecoded_Base64WithWhitespace_Decodes()
    {
        const string text = "+/8B ";

        using var owner = BinaryTextEncoding.RentDecoded(
            text,
            BinaryTextFormat.Base64,
            isSensitive: false,
            out Span<byte> bytes
        );

        var actual = bytes.ToArray();

        Assert.Equal<byte>([0xFB, 0xFF, 0x01], actual);
    }

    [Theory]
    [InlineData("+/8*", BinaryTextFormat.Base64)]
    [InlineData("-_8*", BinaryTextFormat.Base64Url)]
    [InlineData("-_8*", BinaryTextFormat.Base64UrlStrict)]
    [InlineData("FBF", BinaryTextFormat.HexUpper)]
    [InlineData("ZZ", BinaryTextFormat.HexLower)]
    public void RentDecoded_InvalidText_ThrowsFormatException(string text, BinaryTextFormat format)
    {
        Assert.Throws<FormatException>(() =>
        {
            using var owner = BinaryTextEncoding.RentDecoded(
                text,
                format,
                isSensitive: false,
                out Span<byte> _
            );
        });
    }

    [Theory]
    [InlineData("+/8*", BinaryTextFormat.Base64)]
    [InlineData("-_8*", BinaryTextFormat.Base64Url)]
    [InlineData("-_8*", BinaryTextFormat.Base64UrlStrict)]
    [InlineData("FBF", BinaryTextFormat.HexUpper)]
    [InlineData("ZZ", BinaryTextFormat.HexLower)]
    public void RentDecoded_InvalidTextWithMemory_ThrowsFormatException(
        string text,
        BinaryTextFormat format
    )
    {
        Assert.Throws<FormatException>(() =>
        {
            using var owner = BinaryTextEncoding.RentDecoded(
                text,
                format,
                isSensitive: true,
                out Memory<byte> _
            );
        });
    }

    [Theory]
    [InlineData("4141ZZ", BinaryTextFormat.HexUpper)]
    [InlineData("QUJDAR", BinaryTextFormat.Base64UrlStrict)]
    public void RentDecoded_InvalidTextWhenSensitive_ReturnsTheZeroedBuffer(
        string text,
        BinaryTextFormat format
    )
    {
        SecureMemoryPool<byte>.Shared.MemoryQueue.Clear();

        Assert.Throws<FormatException>(() =>
        {
            using var owner = BinaryTextEncoding.RentDecoded(
                text,
                format,
                isSensitive: true,
                out Span<byte> _
            );
        });

        var isReturned = SecureMemoryPool<byte>.Shared.MemoryQueue.TryPeek(out var page);
        Assert.True(isReturned);
        Assert.NotNull(page);
        Span<byte> pageBytes = page;
        var firstNonZero = pageBytes.IndexOfAnyExcept((byte)0);
        Assert.Equal(-1, firstNonZero);
    }

    [Theory]
    [InlineData("4141ZZ", BinaryTextFormat.HexUpper)]
    [InlineData("QUJDAR", BinaryTextFormat.Base64UrlStrict)]
    public void RentDecoded_InvalidTextWithMemoryWhenSensitive_ReturnsTheZeroedBuffer(
        string text,
        BinaryTextFormat format
    )
    {
        SecureMemoryPool<byte>.Shared.MemoryQueue.Clear();

        Assert.Throws<FormatException>(() =>
        {
            using var owner = BinaryTextEncoding.RentDecoded(
                text,
                format,
                isSensitive: true,
                out Memory<byte> _
            );
        });

        var isReturned = SecureMemoryPool<byte>.Shared.MemoryQueue.TryPeek(out var page);
        Assert.True(isReturned);
        Assert.NotNull(page);
        Span<byte> pageBytes = page;
        var firstNonZero = pageBytes.IndexOfAnyExcept((byte)0);
        Assert.Equal(-1, firstNonZero);
    }

    [Fact]
    public void RentDecoded_UndefinedFormat_ThrowsArgumentOutOfRangeException()
    {
        const string text = "+/8B";

        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
        {
            using var owner = BinaryTextEncoding.RentDecoded(
                text,
                (BinaryTextFormat)42,
                isSensitive: false,
                out Span<byte> _
            );
        });

        Assert.Equal("format", exception.ParamName);
    }

    [Fact]
    public void RentDecoded_WhenSensitive_ZeroesTheBytesOnDispose()
    {
        const int length = 5001;
        var data = new byte[length];
        Array.Fill(data, (byte)0x41);
        var text = Convert.ToBase64String(data);

        var owner = BinaryTextEncoding.RentDecoded(
            text,
            BinaryTextFormat.Base64,
            isSensitive: true,
            out Memory<byte> bytes
        );
        var decoded = bytes.ToArray();
        Assert.Equal(length, bytes.Length);
        Assert.All(decoded, value => Assert.Equal(0x41, value));

        owner.Dispose();

        var firstNonZero = owner.Memory.Span.IndexOfAnyExcept((byte)0);
        Assert.Equal(-1, firstNonZero);
    }

    [Theory]
    [MemberData(nameof(InvalidTextsAndMessages))]
    public void RentDecoded_InvalidText_ThrowsTheFormatsMessage(
        string text,
        BinaryTextFormat format,
        string expectedMessage
    )
    {
        var exception = Assert.Throws<FormatException>(() =>
        {
            using var owner = BinaryTextEncoding.RentDecoded(
                text,
                format,
                isSensitive: true,
                out Span<byte> _
            );
        });

        Assert.Equal(expectedMessage, exception.Message);
    }

    #endregion

    #region WriteDecoded Tests

    [Theory]
    [InlineData("+/8B", BinaryTextFormat.Base64)]
    [InlineData("-_8B", BinaryTextFormat.Base64Url)]
    [InlineData("-_8B", BinaryTextFormat.Base64UrlStrict)]
    [InlineData("FBFF01", BinaryTextFormat.HexUpper)]
    [InlineData("fbff01", BinaryTextFormat.HexLower)]
    public void WriteDecoded_KnownText_WritesTheExactBytes(string text, BinaryTextFormat format)
    {
        var writer = new ArrayBufferWriter<byte>();

        var count = BinaryTextEncoding.WriteDecoded(text, format, writer);

        var written = writer.WrittenSpan.ToArray();
        Assert.Equal(3, count);
        Assert.Equal<byte>([0xFB, 0xFF, 0x01], written);
    }

    [Theory]
    [MemberData(nameof(FormatsAndLengths))]
    public void WriteDecoded_Span_AppendsWhatRentDecodedReturns(BinaryTextFormat format, int length)
    {
        var source = RandomNumberGenerator.GetBytes(length);

        using var encodedOwner = BinaryTextEncoding.RentEncoded(
            source,
            format,
            isSensitive: false,
            out Span<char> encoded
        );

        var text = encoded.ToString();

        using var owner = BinaryTextEncoding.RentDecoded(
            text,
            format,
            isSensitive: false,
            out Span<byte> bytes
        );

        var expected = bytes.ToArray();
        var writer = new ArrayBufferWriter<byte>();
        writer.Write("xy"u8);

        var count = BinaryTextEncoding.WriteDecoded(text, format, writer);

        var prefix = writer.WrittenSpan[..2].ToArray();
        var decoded = writer.WrittenSpan[2..].ToArray();
        byte[] expectedPrefix = [(byte)'x', (byte)'y'];
        Assert.Equal(expected.Length, count);
        Assert.Equal(expectedPrefix, prefix);
        Assert.Equal(expected, decoded);
    }

    [Theory]
    [MemberData(nameof(FormatsAndLengths))]
    public void WriteDecoded_SingleSegmentSequence_AppendsWhatRentDecodedReturns(
        BinaryTextFormat format,
        int length
    )
    {
        var source = RandomNumberGenerator.GetBytes(length);

        using var encodedOwner = BinaryTextEncoding.RentEncoded(
            source,
            format,
            isSensitive: false,
            out Span<char> encoded
        );

        var text = encoded.ToString();

        using var owner = BinaryTextEncoding.RentDecoded(
            text,
            format,
            isSensitive: false,
            out Span<byte> bytes
        );

        var expected = bytes.ToArray();
        var writer = new ArrayBufferWriter<byte>();
        writer.Write("xy"u8);
        var memory = text.AsMemory();
        var sequence = new ReadOnlySequence<char>(memory);

        var count = BinaryTextEncoding.WriteDecoded(sequence, format, isSensitive: false, writer);

        var prefix = writer.WrittenSpan[..2].ToArray();
        var decoded = writer.WrittenSpan[2..].ToArray();
        byte[] expectedPrefix = [(byte)'x', (byte)'y'];
        Assert.Equal(expected.Length, count);
        Assert.Equal(expectedPrefix, prefix);
        Assert.Equal(expected, decoded);
    }

    [Theory]
    [MemberData(nameof(FormatsAndLengths))]
    public void WriteDecoded_MultiSegmentSequence_AppendsWhatRentDecodedReturns(
        BinaryTextFormat format,
        int length
    )
    {
        var source = RandomNumberGenerator.GetBytes(length);

        using var encodedOwner = BinaryTextEncoding.RentEncoded(
            source,
            format,
            isSensitive: false,
            out Span<char> encoded
        );

        var text = encoded.ToString();

        using var owner = BinaryTextEncoding.RentDecoded(
            text,
            format,
            isSensitive: false,
            out Span<byte> bytes
        );

        var expected = bytes.ToArray();
        var writer = new ArrayBufferWriter<byte>();
        writer.Write("xy"u8);
        var chars = text.ToCharArray();
        var sequence = CreateOneElementSegments(chars);

        var count = BinaryTextEncoding.WriteDecoded(sequence, format, isSensitive: true, writer);

        var prefix = writer.WrittenSpan[..2].ToArray();
        var decoded = writer.WrittenSpan[2..].ToArray();
        byte[] expectedPrefix = [(byte)'x', (byte)'y'];
        Assert.Equal(expected.Length, count);
        Assert.Equal(expectedPrefix, prefix);
        Assert.Equal(expected, decoded);
    }

    [Fact]
    public void WriteDecoded_CallsGetSpanAndAdvanceOnce()
    {
        var writer = new RecordingBufferWriter<byte>();

        BinaryTextEncoding.WriteDecoded("FBFF01", BinaryTextFormat.HexUpper, writer);

        Assert.Equal(1, writer.GetSpanCount);
        Assert.Equal(1, writer.AdvanceCount);
    }

    [Theory]
    [InlineData("QU| |JD", "414243")]
    [InlineData("QU|\n|JD", "414243")]
    [InlineData("QUI|=", "4142")]
    [InlineData("QU|I=", "4142")]
    public void WriteDecoded_Base64UrlTextAcrossSegments_Decodes(
        string segments,
        string expectedHex
    )
    {
        var parts = segments.Split('|');
        var memories = parts.Select(segment => segment.AsMemory()).ToArray();
        var sequence = CreateSequence(memories);
        var writer = new ArrayBufferWriter<byte>();

        BinaryTextEncoding.WriteDecoded(
            sequence,
            BinaryTextFormat.Base64Url,
            isSensitive: false,
            writer
        );

        var expected = Convert.FromHexString(expectedHex);
        var written = writer.WrittenSpan.ToArray();
        Assert.Equal(expected, written);
    }

    [Theory]
    [InlineData("QU| |JD")]
    [InlineData("QU|\n|JD")]
    [InlineData("QUI|=")]
    [InlineData("QU|I=")]
    public void WriteDecoded_Base64UrlStrictTextAcrossSegments_ThrowsTheAlphabetMessage(
        string segments
    )
    {
        var parts = segments.Split('|');
        var memories = parts.Select(segment => segment.AsMemory()).ToArray();
        var sequence = CreateSequence(memories);
        var writer = new ArrayBufferWriter<byte>();

        var exception = Assert.Throws<FormatException>(() =>
            BinaryTextEncoding.WriteDecoded(
                sequence,
                BinaryTextFormat.Base64UrlStrict,
                isSensitive: false,
                writer
            )
        );

        Assert.Equal(BinaryTextEncoding.StrictBase64UrlAlphabetMessage, exception.Message);
    }

    [Theory]
    [InlineData("+/8*", BinaryTextFormat.Base64)]
    [InlineData("-_8*", BinaryTextFormat.Base64Url)]
    [InlineData("-_8*", BinaryTextFormat.Base64UrlStrict)]
    [InlineData("FBF", BinaryTextFormat.HexUpper)]
    [InlineData("ZZ", BinaryTextFormat.HexLower)]
    [InlineData("4141ZZ", BinaryTextFormat.HexUpper)]
    public void WriteDecoded_InvalidText_LeavesNothingInTheWriter(
        string text,
        BinaryTextFormat format
    )
    {
        var buffer = new byte[64];
        Array.Fill(buffer, (byte)0xEE);
        var writer = new FixedMemoryBufferWriter<byte>(buffer);
        writer.Write("xy"u8);

        Assert.Throws<FormatException>(() => BinaryTextEncoding.WriteDecoded(text, format, writer));

        Assert.Equal(2, writer.WrittenCount);
        var prefix = buffer[..2];
        var firstNonZero = buffer.AsSpan(2).IndexOfAnyExcept((byte)0);
        byte[] expectedPrefix = [(byte)'x', (byte)'y'];
        Assert.Equal(expectedPrefix, prefix);
        Assert.Equal(-1, firstNonZero);
    }

    [Theory]
    [InlineData("AA==", BinaryTextEncoding.StrictBase64UrlAlphabetMessage)]
    [InlineData("A A", BinaryTextEncoding.StrictBase64UrlAlphabetMessage)]
    [InlineData("AA\n", BinaryTextEncoding.StrictBase64UrlAlphabetMessage)]
    [InlineData("+/8B", BinaryTextEncoding.StrictBase64UrlAlphabetMessage)]
    [InlineData("AR", BinaryTextEncoding.StrictBase64UrlLengthMessage)]
    [InlineData("AAB", BinaryTextEncoding.StrictBase64UrlLengthMessage)]
    [InlineData("A", BinaryTextEncoding.StrictBase64UrlLengthMessage)]
    [InlineData("AAAAA", BinaryTextEncoding.StrictBase64UrlLengthMessage)]
    public void WriteDecoded_Base64UrlStrictNonCanonicalText_ThrowsTheStrictMessage(
        string text,
        string expectedMessage
    )
    {
        var buffer = new byte[64];
        Array.Fill(buffer, (byte)0xEE);
        var writer = new FixedMemoryBufferWriter<byte>(buffer);
        writer.Write("xy"u8);

        var exception = Assert.Throws<FormatException>(() =>
            BinaryTextEncoding.WriteDecoded(text, BinaryTextFormat.Base64UrlStrict, writer)
        );

        var firstNonZero = buffer.AsSpan(2).IndexOfAnyExcept((byte)0);
        Assert.Equal(expectedMessage, exception.Message);
        Assert.Equal(2, writer.WrittenCount);
        Assert.Equal(-1, firstNonZero);
    }

    [Theory]
    [MemberData(nameof(InvalidTextsAndMessages))]
    public void WriteDecoded_InvalidText_ThrowsTheFormatsMessage(
        string text,
        BinaryTextFormat format,
        string expectedMessage
    )
    {
        var writer = new ArrayBufferWriter<byte>();

        var exception = Assert.Throws<FormatException>(() =>
            BinaryTextEncoding.WriteDecoded(text, format, writer)
        );

        Assert.Equal(expectedMessage, exception.Message);
        Assert.Equal(0, writer.WrittenCount);
    }

    [Fact]
    public void WriteDecoded_InvalidMultiSegmentTextWhenSensitive_ReturnsTheZeroedRental()
    {
        SecureMemoryPool<char>.Shared.MemoryQueue.Clear();
        var chars = "4141ZZ".ToCharArray();
        var sequence = CreateOneElementSegments(chars);
        var writer = new ArrayBufferWriter<byte>();

        Assert.Throws<FormatException>(() =>
            BinaryTextEncoding.WriteDecoded(
                sequence,
                BinaryTextFormat.HexUpper,
                isSensitive: true,
                writer
            )
        );

        var isReturned = SecureMemoryPool<char>.Shared.MemoryQueue.TryPeek(out var page);
        Assert.True(isReturned);
        Assert.NotNull(page);
        Span<char> pageChars = page;
        var firstNonZero = pageChars.IndexOfAnyExcept('\0');
        Assert.Equal(-1, firstNonZero);
        Assert.Equal(0, writer.WrittenCount);
    }

    [Fact]
    public void WriteDecoded_NullWriter_ThrowsArgumentNullException()
    {
        var exception = Assert.Throws<ArgumentNullException>(() =>
            BinaryTextEncoding.WriteDecoded("FBFF01", BinaryTextFormat.HexUpper, null!)
        );

        Assert.Equal("writer", exception.ParamName);
    }

    [Fact]
    public void WriteDecoded_SequenceWithNullWriter_ThrowsArgumentNullException()
    {
        var chars = "FBFF01".ToCharArray();
        var sequence = CreateOneElementSegments(chars);

        var exception = Assert.Throws<ArgumentNullException>(() =>
            BinaryTextEncoding.WriteDecoded(
                sequence,
                BinaryTextFormat.HexUpper,
                isSensitive: true,
                null!
            )
        );

        Assert.Equal("writer", exception.ParamName);
    }

    [Fact]
    public void WriteDecoded_UndefinedFormat_ThrowsBeforeGetSpan()
    {
        var writer = new RecordingBufferWriter<byte>();

        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            BinaryTextEncoding.WriteDecoded("FBFF01", (BinaryTextFormat)42, writer)
        );

        Assert.Equal("format", exception.ParamName);
        Assert.Equal(0, writer.GetSpanCount);
    }

    [Fact]
    public void WriteDecoded_SequenceWithUndefinedFormat_ThrowsBeforeGetSpan()
    {
        var chars = "FBFF01".ToCharArray();
        var sequence = CreateOneElementSegments(chars);
        var writer = new RecordingBufferWriter<byte>();

        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            BinaryTextEncoding.WriteDecoded(
                sequence,
                (BinaryTextFormat)42,
                isSensitive: true,
                writer
            )
        );

        Assert.Equal("format", exception.ParamName);
        Assert.Equal(0, writer.GetSpanCount);
    }

    [Theory]
    [MemberData(nameof(FormatsAndLengths))]
    public void WriteDecoded_SpanWithRefStructWriter_AppendsWhatRentDecodedReturns(
        BinaryTextFormat format,
        int length
    )
    {
        var source = RandomNumberGenerator.GetBytes(length);

        using var encodedOwner = BinaryTextEncoding.RentEncoded(
            source,
            format,
            isSensitive: false,
            out Span<char> encoded
        );

        var text = encoded.ToString();

        using var owner = BinaryTextEncoding.RentDecoded(
            text,
            format,
            isSensitive: false,
            out Span<byte> bytes
        );

        var expected = bytes.ToArray();
        Span<byte> buffer = new byte[256];
        var writer = buffer.GetFixedBufferWriter();
        var prefixSpan = writer.GetSpan(2);
        var prefixBytes = "xy"u8;
        prefixBytes.CopyTo(prefixSpan);
        writer.Advance(2);

        var count = BinaryTextEncoding.WriteDecoded(text, format, ref writer);

        var prefix = writer.WrittenSpan[..2].ToArray();
        var decoded = writer.WrittenSpan[2..].ToArray();
        byte[] expectedPrefix = [(byte)'x', (byte)'y'];
        Assert.Equal(expected.Length, count);
        Assert.Equal(expectedPrefix, prefix);
        Assert.Equal(expected, decoded);
    }

    [Theory]
    [MemberData(nameof(FormatsAndLengths))]
    public void WriteDecoded_MultiSegmentSequenceWithRefStructWriter_AppendsWhatRentDecodedReturns(
        BinaryTextFormat format,
        int length
    )
    {
        var source = RandomNumberGenerator.GetBytes(length);

        using var encodedOwner = BinaryTextEncoding.RentEncoded(
            source,
            format,
            isSensitive: false,
            out Span<char> encoded
        );

        var text = encoded.ToString();

        using var owner = BinaryTextEncoding.RentDecoded(
            text,
            format,
            isSensitive: false,
            out Span<byte> bytes
        );

        var expected = bytes.ToArray();
        Span<byte> buffer = new byte[256];
        var writer = buffer.GetFixedBufferWriter();
        var prefixSpan = writer.GetSpan(2);
        var prefixBytes = "xy"u8;
        prefixBytes.CopyTo(prefixSpan);
        writer.Advance(2);
        var chars = text.ToCharArray();
        var sequence = CreateOneElementSegments(chars);

        var count = BinaryTextEncoding.WriteDecoded(
            sequence,
            format,
            isSensitive: true,
            ref writer
        );

        var prefix = writer.WrittenSpan[..2].ToArray();
        var decoded = writer.WrittenSpan[2..].ToArray();
        byte[] expectedPrefix = [(byte)'x', (byte)'y'];
        Assert.Equal(expected.Length, count);
        Assert.Equal(expectedPrefix, prefix);
        Assert.Equal(expected, decoded);
    }

    [Theory]
    [InlineData("+/8*", BinaryTextFormat.Base64)]
    [InlineData("-_8*", BinaryTextFormat.Base64Url)]
    [InlineData("-_8*", BinaryTextFormat.Base64UrlStrict)]
    [InlineData("FBF", BinaryTextFormat.HexUpper)]
    [InlineData("ZZ", BinaryTextFormat.HexLower)]
    [InlineData("4141ZZ", BinaryTextFormat.HexUpper)]
    public void WriteDecoded_InvalidTextWithStructWriter_LeavesNothingInTheWriter(
        string text,
        BinaryTextFormat format
    )
    {
        var buffer = new byte[64];
        Array.Fill(buffer, (byte)0xEE);
        var writer = new ArrayStructWriter<byte>(buffer);

        Assert.Throws<FormatException>(() =>
            BinaryTextEncoding.WriteDecoded(text, format, ref writer)
        );

        var firstNonZero = buffer.AsSpan().IndexOfAnyExcept((byte)0);
        Assert.Equal(0, writer.WrittenCount);
        Assert.Equal(0, writer.AdvanceCount);
        Assert.Equal(-1, firstNonZero);
    }

    [Fact]
    public void WriteDecoded_InvalidTextWithRefStructWriter_LeavesNothingInTheWriter()
    {
        const string text = "4141ZZ";
        var buffer = new byte[64];
        Array.Fill(buffer, (byte)0xEE);
        var writer = new FixedSpanBufferWriter<byte>(buffer);
        FormatException? exception = null;

        try
        {
            BinaryTextEncoding.WriteDecoded(text, BinaryTextFormat.HexUpper, ref writer);
        }
        catch (FormatException ex)
        {
            exception = ex;
        }

        var firstNonZero = buffer.AsSpan().IndexOfAnyExcept((byte)0);
        Assert.NotNull(exception);
        Assert.Equal(0, writer.WrittenCount);
        Assert.Equal(-1, firstNonZero);
    }

    [Fact]
    public void WriteDecoded_NullRefWriter_ThrowsArgumentNullException()
    {
        IBufferWriter<byte> writer = null!;

        var exception = Assert.Throws<ArgumentNullException>(() =>
            BinaryTextEncoding.WriteDecoded("FBFF01", BinaryTextFormat.HexUpper, ref writer)
        );

        Assert.Equal("writer", exception.ParamName);
    }

    [Fact]
    public void WriteDecoded_SequenceWithNullRefWriter_ThrowsArgumentNullException()
    {
        IBufferWriter<byte> writer = null!;
        var chars = "FBFF01".ToCharArray();
        var sequence = CreateOneElementSegments(chars);

        var exception = Assert.Throws<ArgumentNullException>(() =>
            BinaryTextEncoding.WriteDecoded(
                sequence,
                BinaryTextFormat.HexUpper,
                isSensitive: true,
                ref writer
            )
        );

        Assert.Equal("writer", exception.ParamName);
    }

    [Fact]
    public void WriteDecoded_UndefinedFormatWithStructWriter_ThrowsBeforeGetSpan()
    {
        var buffer = new byte[16];
        var writer = new ArrayStructWriter<byte>(buffer);

        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            BinaryTextEncoding.WriteDecoded("FBFF01", (BinaryTextFormat)42, ref writer)
        );

        Assert.Equal("format", exception.ParamName);
        Assert.Equal(0, writer.GetSpanCount);
    }

    [Fact]
    public void WriteDecoded_SequenceWithUndefinedFormatAndStructWriter_ThrowsBeforeGetSpan()
    {
        var buffer = new byte[16];
        var writer = new ArrayStructWriter<byte>(buffer);
        var chars = "FBFF01".ToCharArray();
        var sequence = CreateOneElementSegments(chars);

        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            BinaryTextEncoding.WriteDecoded(
                sequence,
                (BinaryTextFormat)42,
                isSensitive: true,
                ref writer
            )
        );

        Assert.Equal("format", exception.ParamName);
        Assert.Equal(0, writer.GetSpanCount);
    }

    #endregion

    #region RentEncoded Tests

    [Theory]
    [InlineData("+/8B", BinaryTextFormat.Base64)]
    [InlineData("-_8B", BinaryTextFormat.Base64Url)]
    [InlineData("-_8B", BinaryTextFormat.Base64UrlStrict)]
    [InlineData("FBFF01", BinaryTextFormat.HexUpper)]
    [InlineData("fbff01", BinaryTextFormat.HexLower)]
    public void RentEncoded_KnownBytes_ReturnsTheExactText(string expected, BinaryTextFormat format)
    {
        using var owner = BinaryTextEncoding.RentEncoded(
            [0xFB, 0xFF, 0x01],
            format,
            isSensitive: false,
            out Span<char> text
        );

        var actual = text.ToString();

        Assert.Equal(expected, actual);
    }

    [Fact]
    public void RentEncoded_WithMemory_ReturnsTheExactText()
    {
        using var owner = BinaryTextEncoding.RentEncoded(
            [0xFB, 0xFF, 0x01],
            BinaryTextFormat.Base64,
            isSensitive: false,
            out Memory<char> text
        );

        var actual = text.Span.ToString();

        Assert.Equal("+/8B", actual);
    }

    [Theory]
    [InlineData(BinaryTextFormat.Base64)]
    [InlineData(BinaryTextFormat.Base64Url)]
    [InlineData(BinaryTextFormat.Base64UrlStrict)]
    [InlineData(BinaryTextFormat.HexUpper)]
    [InlineData(BinaryTextFormat.HexLower)]
    public void RentEncoded_EmptyBytes_ReturnsEmpty(BinaryTextFormat format)
    {
        using var owner = BinaryTextEncoding.RentEncoded(
            [],
            format,
            isSensitive: false,
            out Span<char> text
        );

        Assert.True(text.IsEmpty);
    }

    [Fact]
    public void RentEncoded_UndefinedFormat_ThrowsArgumentOutOfRangeException()
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
        {
            using var owner = BinaryTextEncoding.RentEncoded(
                [0xFB, 0xFF, 0x01],
                (BinaryTextFormat)42,
                isSensitive: false,
                out Span<char> _
            );
        });

        Assert.Equal("format", exception.ParamName);
    }

    [Theory]
    [InlineData(BinaryTextFormat.Base64, 0)]
    [InlineData(BinaryTextFormat.Base64, 1)]
    [InlineData(BinaryTextFormat.Base64, 2)]
    [InlineData(BinaryTextFormat.Base64, 3)]
    [InlineData(BinaryTextFormat.Base64, 64)]
    [InlineData(BinaryTextFormat.Base64Url, 0)]
    [InlineData(BinaryTextFormat.Base64Url, 1)]
    [InlineData(BinaryTextFormat.Base64Url, 2)]
    [InlineData(BinaryTextFormat.Base64Url, 3)]
    [InlineData(BinaryTextFormat.Base64Url, 64)]
    [InlineData(BinaryTextFormat.Base64UrlStrict, 0)]
    [InlineData(BinaryTextFormat.Base64UrlStrict, 1)]
    [InlineData(BinaryTextFormat.Base64UrlStrict, 2)]
    [InlineData(BinaryTextFormat.Base64UrlStrict, 3)]
    [InlineData(BinaryTextFormat.Base64UrlStrict, 64)]
    [InlineData(BinaryTextFormat.HexUpper, 0)]
    [InlineData(BinaryTextFormat.HexUpper, 1)]
    [InlineData(BinaryTextFormat.HexUpper, 2)]
    [InlineData(BinaryTextFormat.HexUpper, 3)]
    [InlineData(BinaryTextFormat.HexUpper, 64)]
    [InlineData(BinaryTextFormat.HexLower, 0)]
    [InlineData(BinaryTextFormat.HexLower, 1)]
    [InlineData(BinaryTextFormat.HexLower, 2)]
    [InlineData(BinaryTextFormat.HexLower, 3)]
    [InlineData(BinaryTextFormat.HexLower, 64)]
    public void RentEncoded_ThenRentDecoded_RoundTrips(BinaryTextFormat format, int length)
    {
        var expected = RandomNumberGenerator.GetBytes(length);

        using var encodedOwner = BinaryTextEncoding.RentEncoded(
            expected,
            format,
            isSensitive: false,
            out Span<char> text
        );
        using var decodedOwner = BinaryTextEncoding.RentDecoded(
            text,
            format,
            isSensitive: false,
            out Span<byte> actual
        );

        var actualBytes = actual.ToArray();

        Assert.Equal<byte>(expected, actualBytes);
    }

    [Theory]
    [MemberData(nameof(Formats))]
    public void RentEncoded_BytesTooLongToEncode_ThrowsArgumentOutOfRangeException(
        BinaryTextFormat format
    )
    {
        var tooLong = TooLongToEncode(format);

        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
        {
            ref var noElement = ref Unsafe.NullRef<byte>();
            var bytes = MemoryMarshal.CreateReadOnlySpan(ref noElement, tooLong);
            BinaryTextEncoding.RentEncoded(bytes, format, isSensitive: false, out Memory<char> _);
        });

        Assert.Equal("bytes", exception.ParamName);
    }

    #endregion

    #region WriteEncoded Tests

    [Theory]
    [InlineData("+/8B", BinaryTextFormat.Base64)]
    [InlineData("-_8B", BinaryTextFormat.Base64Url)]
    [InlineData("-_8B", BinaryTextFormat.Base64UrlStrict)]
    [InlineData("FBFF01", BinaryTextFormat.HexUpper)]
    [InlineData("fbff01", BinaryTextFormat.HexLower)]
    public void WriteEncoded_KnownBytes_WritesTheExactText(string expected, BinaryTextFormat format)
    {
        var writer = new ArrayBufferWriter<char>();

        var count = BinaryTextEncoding.WriteEncoded([0xFB, 0xFF, 0x01], format, writer);

        var written = writer.WrittenSpan.ToString();
        Assert.Equal(expected.Length, count);
        Assert.Equal(expected, written);
    }

    [Theory]
    [MemberData(nameof(FormatsAndLengths))]
    public void WriteEncoded_Span_AppendsWhatRentEncodedReturns(BinaryTextFormat format, int length)
    {
        var bytes = RandomNumberGenerator.GetBytes(length);

        using var owner = BinaryTextEncoding.RentEncoded(
            bytes,
            format,
            isSensitive: false,
            out Span<char> text
        );

        var expected = text.ToString();
        var writer = new ArrayBufferWriter<char>();
        var prefix = "xy".AsSpan();
        writer.Write(prefix);

        var count = BinaryTextEncoding.WriteEncoded(bytes, format, writer);

        var written = writer.WrittenSpan.ToString();
        Assert.Equal(expected.Length, count);
        Assert.Equal("xy" + expected, written);
    }

    [Theory]
    [MemberData(nameof(FormatsAndLengths))]
    public void WriteEncoded_SingleSegmentSequence_AppendsWhatRentEncodedReturns(
        BinaryTextFormat format,
        int length
    )
    {
        var bytes = RandomNumberGenerator.GetBytes(length);

        using var owner = BinaryTextEncoding.RentEncoded(
            bytes,
            format,
            isSensitive: false,
            out Span<char> text
        );

        var expected = text.ToString();
        var writer = new ArrayBufferWriter<char>();
        var prefix = "xy".AsSpan();
        writer.Write(prefix);

        var sequence = new ReadOnlySequence<byte>(bytes);

        var count = BinaryTextEncoding.WriteEncoded(sequence, format, isSensitive: false, writer);

        var written = writer.WrittenSpan.ToString();
        Assert.Equal(expected.Length, count);
        Assert.Equal("xy" + expected, written);
    }

    [Theory]
    [MemberData(nameof(FormatsAndLengths))]
    public void WriteEncoded_MultiSegmentSequence_AppendsWhatRentEncodedReturns(
        BinaryTextFormat format,
        int length
    )
    {
        var bytes = RandomNumberGenerator.GetBytes(length);

        using var owner = BinaryTextEncoding.RentEncoded(
            bytes,
            format,
            isSensitive: false,
            out Span<char> text
        );

        var expected = text.ToString();
        var writer = new ArrayBufferWriter<char>();
        var prefix = "xy".AsSpan();
        writer.Write(prefix);

        var sequence = CreateOneElementSegments(bytes);

        var count = BinaryTextEncoding.WriteEncoded(sequence, format, isSensitive: true, writer);

        var written = writer.WrittenSpan.ToString();
        Assert.Equal(expected.Length, count);
        Assert.Equal("xy" + expected, written);
    }

    [Fact]
    public void WriteEncoded_CallsGetSpanAndAdvanceOnce()
    {
        var writer = new RecordingBufferWriter<char>();

        BinaryTextEncoding.WriteEncoded([0xFB, 0xFF, 0x01], BinaryTextFormat.HexUpper, writer);

        Assert.Equal(1, writer.GetSpanCount);
        Assert.Equal(1, writer.AdvanceCount);
    }

    [Fact]
    public void WriteEncoded_NullWriter_ThrowsArgumentNullException()
    {
        var exception = Assert.Throws<ArgumentNullException>(() =>
            BinaryTextEncoding.WriteEncoded([0xFB, 0xFF, 0x01], BinaryTextFormat.HexUpper, null!)
        );

        Assert.Equal("writer", exception.ParamName);
    }

    [Fact]
    public void WriteEncoded_SequenceWithNullWriter_ThrowsArgumentNullException()
    {
        var bytes = CreateOneElementSegments<byte>([1, 2, 3]);

        var exception = Assert.Throws<ArgumentNullException>(() =>
            BinaryTextEncoding.WriteEncoded(
                bytes,
                BinaryTextFormat.HexUpper,
                isSensitive: true,
                null!
            )
        );

        Assert.Equal("writer", exception.ParamName);
    }

    [Fact]
    public void WriteEncoded_UndefinedFormat_ThrowsBeforeGetSpan()
    {
        var writer = new RecordingBufferWriter<char>();

        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            BinaryTextEncoding.WriteEncoded([0xFB, 0xFF, 0x01], (BinaryTextFormat)42, writer)
        );

        Assert.Equal("format", exception.ParamName);
        Assert.Equal(0, writer.GetSpanCount);
    }

    [Fact]
    public void WriteEncoded_SequenceWithUndefinedFormat_ThrowsBeforeGetSpan()
    {
        var writer = new RecordingBufferWriter<char>();
        var bytes = CreateOneElementSegments<byte>([1, 2, 3]);

        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            BinaryTextEncoding.WriteEncoded(bytes, (BinaryTextFormat)42, isSensitive: true, writer)
        );

        Assert.Equal("format", exception.ParamName);
        Assert.Equal(0, writer.GetSpanCount);
    }

    [Theory]
    [MemberData(nameof(FormatsAndLengths))]
    public void WriteEncoded_SpanWithRefStructWriter_AppendsWhatRentEncodedReturns(
        BinaryTextFormat format,
        int length
    )
    {
        var bytes = RandomNumberGenerator.GetBytes(length);

        using var owner = BinaryTextEncoding.RentEncoded(
            bytes,
            format,
            isSensitive: false,
            out Span<char> text
        );

        var expected = text.ToString();
        Span<char> buffer = new char[256];
        var writer = buffer.GetFixedBufferWriter();
        var prefixSpan = writer.GetSpan(2);
        var prefix = "xy".AsSpan();
        prefix.CopyTo(prefixSpan);
        writer.Advance(2);

        var count = BinaryTextEncoding.WriteEncoded(bytes, format, ref writer);

        var written = writer.WrittenSpan.ToString();
        Assert.Equal(expected.Length, count);
        Assert.Equal("xy" + expected, written);
    }

    [Theory]
    [MemberData(nameof(FormatsAndLengths))]
    public void WriteEncoded_MultiSegmentSequenceWithRefStructWriter_AppendsWhatRentEncodedReturns(
        BinaryTextFormat format,
        int length
    )
    {
        var bytes = RandomNumberGenerator.GetBytes(length);

        using var owner = BinaryTextEncoding.RentEncoded(
            bytes,
            format,
            isSensitive: false,
            out Span<char> text
        );

        var expected = text.ToString();
        Span<char> buffer = new char[256];
        var writer = buffer.GetFixedBufferWriter();
        var prefixSpan = writer.GetSpan(2);
        var prefix = "xy".AsSpan();
        prefix.CopyTo(prefixSpan);
        writer.Advance(2);
        var sequence = CreateOneElementSegments(bytes);

        var count = BinaryTextEncoding.WriteEncoded(
            sequence,
            format,
            isSensitive: true,
            ref writer
        );

        var written = writer.WrittenSpan.ToString();
        Assert.Equal(expected.Length, count);
        Assert.Equal("xy" + expected, written);
    }

    [Fact]
    public void WriteEncoded_StructWriter_KeepsItsPositionAcrossCalls()
    {
        var buffer = new char[16];
        var writer = new ArrayStructWriter<char>(buffer);
        byte[] bytes = [0xFB, 0xFF, 0x01];

        BinaryTextEncoding.WriteEncoded(bytes, BinaryTextFormat.HexUpper, ref writer);
        BinaryTextEncoding.WriteEncoded(bytes, BinaryTextFormat.HexUpper, ref writer);

        Assert.Equal(12, writer.WrittenCount);
        Assert.Equal(2, writer.GetSpanCount);
        Assert.Equal(2, writer.AdvanceCount);
    }

    [Fact]
    public void WriteEncoded_NullRefWriter_ThrowsArgumentNullException()
    {
        IBufferWriter<char> writer = null!;
        byte[] bytes = [0xFB, 0xFF, 0x01];

        var exception = Assert.Throws<ArgumentNullException>(() =>
            BinaryTextEncoding.WriteEncoded(bytes, BinaryTextFormat.HexUpper, ref writer)
        );

        Assert.Equal("writer", exception.ParamName);
    }

    [Fact]
    public void WriteEncoded_SequenceWithNullRefWriter_ThrowsArgumentNullException()
    {
        IBufferWriter<char> writer = null!;
        var bytes = CreateOneElementSegments<byte>([1, 2, 3]);

        var exception = Assert.Throws<ArgumentNullException>(() =>
            BinaryTextEncoding.WriteEncoded(
                bytes,
                BinaryTextFormat.HexUpper,
                isSensitive: true,
                ref writer
            )
        );

        Assert.Equal("writer", exception.ParamName);
    }

    [Fact]
    public void WriteEncoded_UndefinedFormatWithStructWriter_ThrowsBeforeGetSpan()
    {
        var buffer = new char[16];
        var writer = new ArrayStructWriter<char>(buffer);
        byte[] bytes = [0xFB, 0xFF, 0x01];

        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            BinaryTextEncoding.WriteEncoded(bytes, (BinaryTextFormat)42, ref writer)
        );

        Assert.Equal("format", exception.ParamName);
        Assert.Equal(0, writer.GetSpanCount);
    }

    [Fact]
    public void WriteEncoded_SequenceWithUndefinedFormatAndStructWriter_ThrowsBeforeGetSpan()
    {
        var buffer = new char[16];
        var writer = new ArrayStructWriter<char>(buffer);
        var bytes = CreateOneElementSegments<byte>([1, 2, 3]);

        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            BinaryTextEncoding.WriteEncoded(
                bytes,
                (BinaryTextFormat)42,
                isSensitive: true,
                ref writer
            )
        );

        Assert.Equal("format", exception.ParamName);
        Assert.Equal(0, writer.GetSpanCount);
    }

    [Fact]
    public void WriteEncoded_RefStructWriterTooSmall_ThrowsBeforeWriting()
    {
        var buffer = new char[4];
        var writer = new FixedSpanBufferWriter<char>(buffer);
        byte[] bytes = [0xFB, 0xFF, 0x01];
        InvalidOperationException? exception = null;

        try
        {
            BinaryTextEncoding.WriteEncoded(bytes, BinaryTextFormat.HexUpper, ref writer);
        }
        catch (InvalidOperationException ex)
        {
            exception = ex;
        }

        Assert.NotNull(exception);
        Assert.Equal(0, writer.WrittenCount);
    }

    [Theory]
    [MemberData(nameof(Formats))]
    public void WriteEncoded_BytesTooLongToEncode_ThrowsArgumentOutOfRangeException(
        BinaryTextFormat format
    )
    {
        var tooLong = TooLongToEncode(format);
        var writer = new ArrayBufferWriter<char>();

        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
        {
            ref var noElement = ref Unsafe.NullRef<byte>();
            var bytes = MemoryMarshal.CreateReadOnlySpan(ref noElement, tooLong);
            BinaryTextEncoding.WriteEncoded(bytes, format, writer);
        });

        Assert.Equal("bytes", exception.ParamName);
        Assert.Equal(0, writer.WrittenCount);
    }

    [Theory]
    [MemberData(nameof(Formats))]
    public void WriteEncoded_SequenceTooLongToEncode_ThrowsArgumentOutOfRangeException(
        BinaryTextFormat format
    )
    {
        var tooLong = TooLongToEncode(format);
        var writer = new ArrayBufferWriter<char>();
        var manager = new NoMemoryManager(tooLong);
        var bytes = new ReadOnlySequence<byte>(manager.Memory);

        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            BinaryTextEncoding.WriteEncoded(bytes, format, isSensitive: false, writer)
        );

        Assert.Equal("bytes", exception.ParamName);
        Assert.Equal(0, writer.WrittenCount);
    }

    #endregion

    #region GetEncodedLength Tests

    [Theory]
    [MemberData(nameof(Formats))]
    public void GetEncodedLength_EveryCountUpTo256_EqualsRentEncodedsLength(BinaryTextFormat format)
    {
        for (var count = 0; count <= 256; count++)
        {
            using var owner = BinaryTextEncoding.RentEncoded(
                new byte[count],
                format,
                isSensitive: false,
                out Span<char> text
            );

            var actual = BinaryTextEncoding.GetEncodedLength(count, format);

            Assert.Equal(text.Length, actual);
        }
    }

    [Theory]
    [InlineData(BinaryTextFormat.Base64, 1_610_612_733, 2_147_483_644)]
    [InlineData(BinaryTextFormat.Base64UrlStrict, 1_610_612_733, 2_147_483_644)]
    [InlineData(BinaryTextFormat.HexLower, 1_073_741_823, 2_147_483_646)]
    [InlineData(BinaryTextFormat.Base32, 1_342_177_279, 2_147_483_647)]
    public void GetEncodedLength_LargestCount_ReturnsTheLength(
        BinaryTextFormat format,
        int byteCount,
        int expected
    )
    {
        var actual = BinaryTextEncoding.GetEncodedLength(byteCount, format);

        Assert.Equal(expected, actual);
    }

    [Theory]
    [InlineData(BinaryTextFormat.Base64, 1_610_612_734)]
    [InlineData(BinaryTextFormat.Base64Url, 1_610_612_734)]
    [InlineData(BinaryTextFormat.HexUpper, 1_073_741_824)]
    [InlineData(BinaryTextFormat.Base32, 1_342_177_280)]
    public void GetEncodedLength_CountWhoseTextPassesIntMaxValue_ThrowsArgumentOutOfRangeException(
        BinaryTextFormat format,
        int byteCount
    )
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            BinaryTextEncoding.GetEncodedLength(byteCount, format)
        );

        Assert.Equal("byteCount", exception.ParamName);
    }

    [Fact]
    public void GetEncodedLength_NegativeCount_ThrowsArgumentOutOfRangeException()
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            BinaryTextEncoding.GetEncodedLength(-1, BinaryTextFormat.Base64)
        );

        Assert.Equal("byteCount", exception.ParamName);
    }

    [Fact]
    public void GetEncodedLength_UndefinedFormat_ThrowsArgumentOutOfRangeException()
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            BinaryTextEncoding.GetEncodedLength(3, (BinaryTextFormat)42)
        );

        Assert.Equal("format", exception.ParamName);
    }

    #endregion

    #region GetMaxDecodedLength Tests

    [Theory]
    [MemberData(nameof(Formats))]
    public void GetMaxDecodedLength_EveryTextUpTo256Bytes_IsAtLeastTheDecodedLength(
        BinaryTextFormat format
    )
    {
        for (var count = 0; count <= 256; count++)
        {
            var bytes = RandomNumberGenerator.GetBytes(count);
            using var encodedOwner = BinaryTextEncoding.RentEncoded(
                bytes,
                format,
                isSensitive: false,
                out Span<char> text
            );
            using var decodedOwner = BinaryTextEncoding.RentDecoded(
                text,
                format,
                isSensitive: false,
                out Span<byte> decoded
            );

            var actual = BinaryTextEncoding.GetMaxDecodedLength(text.Length, format);

            Assert.True(actual >= decoded.Length);
        }
    }

    [Theory]
    [MemberData(nameof(Formats))]
    public void GetMaxDecodedLength_IntMaxValue_ReturnsAPositiveLength(BinaryTextFormat format)
    {
        var actual = BinaryTextEncoding.GetMaxDecodedLength(int.MaxValue, format);

        Assert.True(actual > 0);
    }

    [Fact]
    public void GetMaxDecodedLength_NegativeLength_ThrowsArgumentOutOfRangeException()
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            BinaryTextEncoding.GetMaxDecodedLength(-1, BinaryTextFormat.Base64)
        );

        Assert.Equal("textLength", exception.ParamName);
    }

    [Fact]
    public void GetMaxDecodedLength_UndefinedFormat_ThrowsArgumentOutOfRangeException()
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            BinaryTextEncoding.GetMaxDecodedLength(4, (BinaryTextFormat)42)
        );

        Assert.Equal("format", exception.ParamName);
    }

    #endregion

    #region GetDecodedLength Tests

    [Theory]
    [InlineData(BinaryTextFormat.Base64UrlStrict)]
    [InlineData(BinaryTextFormat.HexUpper)]
    [InlineData(BinaryTextFormat.HexLower)]
    [InlineData(BinaryTextFormat.Base32)]
    public void GetDecodedLength_EveryStrictOrHexTextUpTo256Bytes_EqualsTheByteCount(
        BinaryTextFormat format
    )
    {
        for (var count = 0; count <= 256; count++)
        {
            var textLength = BinaryTextEncoding.GetEncodedLength(count, format);

            var actual = BinaryTextEncoding.GetDecodedLength(textLength, format);

            Assert.Equal(count, actual);
        }
    }

    [Theory]
    [InlineData(
        BinaryTextFormat.Base64UrlStrict,
        1,
        BinaryTextEncoding.StrictBase64UrlLengthMessage
    )]
    [InlineData(
        BinaryTextFormat.Base64UrlStrict,
        5,
        BinaryTextEncoding.StrictBase64UrlLengthMessage
    )]
    [InlineData(BinaryTextFormat.HexUpper, 3, BinaryTextEncoding.InvalidHexMessage)]
    [InlineData(BinaryTextFormat.HexLower, 1, BinaryTextEncoding.InvalidHexMessage)]
    [InlineData(BinaryTextFormat.Base32, 1, BinaryTextEncoding.InvalidBase32Message)]
    [InlineData(BinaryTextFormat.Base32, 3, BinaryTextEncoding.InvalidBase32Message)]
    [InlineData(BinaryTextFormat.Base32, 14, BinaryTextEncoding.InvalidBase32Message)]
    public void GetDecodedLength_LengthNoTextHas_ThrowsFormatException(
        BinaryTextFormat format,
        int textLength,
        string message
    )
    {
        var exception = Assert.Throws<FormatException>(() =>
            BinaryTextEncoding.GetDecodedLength(textLength, format)
        );

        Assert.Equal(message, exception.Message);
    }

    [Theory]
    [InlineData(BinaryTextFormat.Base64)]
    [InlineData(BinaryTextFormat.Base64Url)]
    public void GetDecodedLength_PaddedOrSpacedFormat_ThrowsArgumentException(
        BinaryTextFormat format
    )
    {
        var exception = Assert.Throws<ArgumentException>(() =>
            BinaryTextEncoding.GetDecodedLength(4, format)
        );

        Assert.Equal("format", exception.ParamName);
    }

    [Fact]
    public void GetDecodedLength_NegativeLength_ThrowsArgumentOutOfRangeException()
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            BinaryTextEncoding.GetDecodedLength(-1, BinaryTextFormat.HexUpper)
        );

        Assert.Equal("textLength", exception.ParamName);
    }

    [Fact]
    public void GetDecodedLength_UndefinedFormat_ThrowsArgumentOutOfRangeException()
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            BinaryTextEncoding.GetDecodedLength(4, (BinaryTextFormat)42)
        );

        Assert.Equal("format", exception.ParamName);
    }

    #endregion

    #region IsValid Tests

    [Theory]
    [MemberData(nameof(Formats))]
    public void IsValid_EveryTextUpToFourCharacters_MatchesWhatRentDecodedAccepts(
        BinaryTextFormat format
    )
    {
        foreach (var text in TextsUpToFourCharacters())
        {
            var accepts = RentDecodedAccepts(text, format);

            var isValid = BinaryTextEncoding.IsValid(text, format);

            Assert.True(isValid == accepts, text);
        }
    }

    [Theory]
    [MemberData(nameof(InvalidTexts))]
    public void IsValid_InvalidText_ReturnsFalse(string text, BinaryTextFormat format)
    {
        var isValid = BinaryTextEncoding.IsValid(text, format);

        Assert.False(isValid);
    }

    [Theory]
    [MemberData(nameof(LenientTexts))]
    public void IsValid_LenientText_ReturnsTrue(string text, BinaryTextFormat format)
    {
        var isValid = BinaryTextEncoding.IsValid(text, format);

        Assert.True(isValid);
    }

    [Fact]
    public void IsValid_UndefinedFormat_ThrowsArgumentOutOfRangeException()
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            BinaryTextEncoding.IsValid("AAAA", (BinaryTextFormat)42)
        );

        Assert.Equal("format", exception.ParamName);
    }

    #endregion

    #region IsValidUtf8 Tests

    [Theory]
    [MemberData(nameof(Formats))]
    public void IsValidUtf8_EveryTextUpToFourCharacters_MatchesWhatRentDecodedAccepts(
        BinaryTextFormat format
    )
    {
        foreach (var text in TextsUpToFourCharacters())
        {
            var accepts = RentDecodedAccepts(text, format);
            var utf8Text = Encoding.UTF8.GetBytes(text);

            var isValidUtf8 = BinaryTextEncoding.IsValidUtf8(utf8Text, format);

            Assert.True(isValidUtf8 == accepts, text);
        }
    }

    [Theory]
    [MemberData(nameof(InvalidTexts))]
    public void IsValidUtf8_InvalidText_ReturnsFalse(string text, BinaryTextFormat format)
    {
        var utf8Text = Encoding.UTF8.GetBytes(text);

        var isValidUtf8 = BinaryTextEncoding.IsValidUtf8(utf8Text, format);

        Assert.False(isValidUtf8);
    }

    [Theory]
    [MemberData(nameof(LenientTexts))]
    public void IsValidUtf8_LenientText_ReturnsTrue(string text, BinaryTextFormat format)
    {
        var utf8Text = Encoding.UTF8.GetBytes(text);

        var isValidUtf8 = BinaryTextEncoding.IsValidUtf8(utf8Text, format);

        Assert.True(isValidUtf8);
    }

    [Fact]
    public void IsValidUtf8_UndefinedFormat_ThrowsArgumentOutOfRangeException()
    {
        var utf8Text = "AAAA"u8.ToArray();

        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            BinaryTextEncoding.IsValidUtf8(utf8Text, (BinaryTextFormat)42)
        );

        Assert.Equal("format", exception.ParamName);
    }

    #endregion

    #region TryEncode Tests

    [Theory]
    [MemberData(nameof(Formats))]
    public void TryEncode_EveryLengthUpTo256_WritesWhatRentEncodedReturns(BinaryTextFormat format)
    {
        for (var length = 0; length <= 256; length++)
        {
            var bytes = RandomNumberGenerator.GetBytes(length);
            using var owner = BinaryTextEncoding.RentEncoded(
                bytes,
                format,
                isSensitive: false,
                out Span<char> expected
            );
            var destination = new char[expected.Length];
            destination.AsSpan().Fill('x');

            var result = BinaryTextEncoding.TryEncode(
                bytes,
                format,
                destination,
                out var charsWritten
            );

            var expectedText = expected.ToString();
            var actualText = new string(destination);

            Assert.True(result);
            Assert.Equal(expected.Length, charsWritten);
            Assert.Equal(expectedText, actualText);
        }
    }

    [Theory]
    [MemberData(nameof(Formats))]
    public void TryEncode_DestinationOneShort_ReturnsFalseAndWritesNothing(BinaryTextFormat format)
    {
        for (var length = 1; length <= 64; length++)
        {
            var bytes = RandomNumberGenerator.GetBytes(length);
            var encodedLength = BinaryTextEncoding.GetEncodedLength(length, format);
            var destination = new char[encodedLength - 1];
            destination.AsSpan().Fill('x');

            var result = BinaryTextEncoding.TryEncode(
                bytes,
                format,
                destination,
                out var charsWritten
            );

            var firstChanged = destination.AsSpan().IndexOfAnyExcept('x');

            Assert.False(result);
            Assert.Equal(0, charsWritten);
            Assert.Equal(-1, firstChanged);
        }
    }

    [Fact]
    public void TryEncode_UndefinedFormat_ThrowsBeforeWriting()
    {
        var destination = new char[16];
        destination.AsSpan().Fill('x');
        byte[] bytes = [1, 2, 3];

        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            BinaryTextEncoding.TryEncode(bytes, (BinaryTextFormat)42, destination, out _)
        );

        var firstChanged = destination.AsSpan().IndexOfAnyExcept('x');

        Assert.Equal("format", exception.ParamName);
        Assert.Equal(-1, firstChanged);
    }

    [Theory]
    [MemberData(nameof(Formats))]
    public void TryEncode_BytesTooLongToEncode_ThrowsArgumentOutOfRangeException(
        BinaryTextFormat format
    )
    {
        var tooLong = TooLongToEncode(format);
        var destination = new char[4];

        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
        {
            ref var noElement = ref Unsafe.NullRef<byte>();
            var bytes = MemoryMarshal.CreateReadOnlySpan(ref noElement, tooLong);
            BinaryTextEncoding.TryEncode(bytes, format, destination, out _);
        });

        Assert.Equal("bytes", exception.ParamName);
    }

    #endregion

    #region TryDecode Tests

    [Theory]
    [MemberData(nameof(Formats))]
    public void TryDecode_EveryLengthUpTo256_WritesWhatRentDecodedReturns(BinaryTextFormat format)
    {
        for (var length = 0; length <= 256; length++)
        {
            var bytes = RandomNumberGenerator.GetBytes(length);
            using var encoded = BinaryTextEncoding.RentEncoded(
                bytes,
                format,
                isSensitive: false,
                out Span<char> text
            );
            var destination = new byte[length];
            destination.AsSpan().Fill(0xEE);

            var result = BinaryTextEncoding.TryDecode(text, format, destination, out var written);

            Assert.True(result);
            Assert.Equal(length, written);
            Assert.Equal(bytes, destination);
        }
    }

    [Theory]
    [MemberData(nameof(Formats))]
    public void TryDecode_EveryTextUpToFourCharacters_MatchesRentDecoded(BinaryTextFormat format)
    {
        foreach (var text in TextsUpToFourCharacters())
        {
            var accepts = RentDecodedAccepts(text, format);
            if (!accepts)
            {
                Assert.Throws<FormatException>(() =>
                    BinaryTextEncoding.TryDecode(text, format, new byte[4], out _)
                );
                continue;
            }

            using var owner = BinaryTextEncoding.RentDecoded(
                text,
                format,
                isSensitive: false,
                out Span<byte> expected
            );
            var destination = new byte[expected.Length];
            destination.AsSpan().Fill(0xEE);

            var result = BinaryTextEncoding.TryDecode(text, format, destination, out var written);
            var isEqual = expected.SequenceEqual(destination);

            Assert.True(result, text);
            Assert.True(
                written == expected.Length,
                $"{text}: wrote {written}, expected {expected.Length}"
            );
            Assert.True(isEqual, text);
        }
    }

    [Theory]
    [MemberData(nameof(LenientTexts))]
    public void TryDecode_LenientText_WritesWhatRentDecodedReturns(
        string text,
        BinaryTextFormat format
    )
    {
        using var owner = BinaryTextEncoding.RentDecoded(
            text,
            format,
            isSensitive: false,
            out Span<byte> expected
        );
        var destination = new byte[expected.Length];
        destination.AsSpan().Fill(0xEE);

        var result = BinaryTextEncoding.TryDecode(text, format, destination, out var written);
        var isEqual = expected.SequenceEqual(destination);

        Assert.True(result);
        Assert.Equal(expected.Length, written);
        Assert.True(isEqual);
    }

    [Theory]
    [MemberData(nameof(Formats))]
    public void TryDecode_DestinationOneShort_ReturnsFalseAndWritesNothing(BinaryTextFormat format)
    {
        for (var length = 1; length <= 64; length++)
        {
            var bytes = RandomNumberGenerator.GetBytes(length);
            using var encoded = BinaryTextEncoding.RentEncoded(
                bytes,
                format,
                isSensitive: false,
                out Span<char> text
            );
            var destination = new byte[length - 1];
            destination.AsSpan().Fill(0xEE);

            var result = BinaryTextEncoding.TryDecode(text, format, destination, out var written);
            var firstChanged = destination.AsSpan().IndexOfAnyExcept((byte)0xEE);

            Assert.False(result);
            Assert.Equal(0, written);
            Assert.Equal(-1, firstChanged);
        }
    }

    [Theory]
    [MemberData(nameof(InvalidTextsAndMessages))]
    public void TryDecode_InvalidText_ThrowsTheFormatsMessageAndZeroesTheDestination(
        string text,
        BinaryTextFormat format,
        string expectedMessage
    )
    {
        var destination = new byte[64];
        destination.AsSpan().Fill(0xEE);

        var exception = Assert.Throws<FormatException>(() =>
            BinaryTextEncoding.TryDecode(text, format, destination, out _)
        );

        var firstNonZero = destination.AsSpan().IndexOfAnyExcept((byte)0);

        Assert.Equal(expectedMessage, exception.Message);
        Assert.Equal(-1, firstNonZero);
    }

    [Fact]
    public void TryDecode_InvalidTextAndShortDestination_ThrowsTheFormatsMessage()
    {
        byte[] destination = [];

        var exception = Assert.Throws<FormatException>(() =>
            BinaryTextEncoding.TryDecode("-_8*", BinaryTextFormat.Base64Url, destination, out _)
        );

        Assert.Equal(BinaryTextEncoding.InvalidBase64UrlMessage, exception.Message);
    }

    [Fact]
    public void TryDecode_PaddedTextIntoExactDestination_ReturnsTheZeroedRental()
    {
        SecureMemoryPool<byte>.Shared.MemoryQueue.Clear();
        var destination = new byte[1];

        var result = BinaryTextEncoding.TryDecode(
            "gA==",
            BinaryTextFormat.Base64,
            destination,
            out _
        );

        Assert.True(result);
        var isReturned = SecureMemoryPool<byte>.Shared.MemoryQueue.TryPeek(out var page);
        Assert.True(isReturned);
        Assert.NotNull(page);
        Span<byte> pageBytes = page;
        var firstChanged = pageBytes.IndexOfAnyExcept((byte)0);
        Assert.Equal(-1, firstChanged);
    }

    [Fact]
    public void TryDecode_UndefinedFormat_ThrowsBeforeWriting()
    {
        var destination = new byte[16];
        destination.AsSpan().Fill(0xEE);

        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            BinaryTextEncoding.TryDecode("AAAA", (BinaryTextFormat)42, destination, out _)
        );

        var firstChanged = destination.AsSpan().IndexOfAnyExcept((byte)0xEE);

        Assert.Equal("format", exception.ParamName);
        Assert.Equal(-1, firstChanged);
    }

    #endregion

    #region TryEncodeUtf8 Tests

    [Theory]
    [MemberData(nameof(Formats))]
    public void TryEncodeUtf8_EveryLengthUpTo256_WritesWhatRentEncodedReturns(
        BinaryTextFormat format
    )
    {
        for (var length = 0; length <= 256; length++)
        {
            var bytes = RandomNumberGenerator.GetBytes(length);
            using var owner = BinaryTextEncoding.RentEncoded(
                bytes,
                format,
                isSensitive: false,
                out Span<char> expected
            );
            var destination = new byte[expected.Length];
            destination.AsSpan().Fill(0xEE);

            var result = BinaryTextEncoding.TryEncodeUtf8(
                bytes,
                format,
                destination,
                out var bytesWritten
            );

            var expectedText = expected.ToString();
            var actualText = Encoding.ASCII.GetString(destination[..bytesWritten]);

            Assert.True(result);
            Assert.Equal(expected.Length, bytesWritten);
            Assert.Equal(expectedText, actualText);
        }
    }

    [Theory]
    [MemberData(nameof(Formats))]
    public void TryEncodeUtf8_DestinationOneShort_ReturnsFalseAndWritesNothing(
        BinaryTextFormat format
    )
    {
        for (var length = 1; length <= 64; length++)
        {
            var bytes = RandomNumberGenerator.GetBytes(length);
            var encodedLength = BinaryTextEncoding.GetEncodedLength(length, format);
            var destination = new byte[encodedLength - 1];
            destination.AsSpan().Fill(0xEE);

            var result = BinaryTextEncoding.TryEncodeUtf8(
                bytes,
                format,
                destination,
                out var bytesWritten
            );

            var firstChanged = destination.AsSpan().IndexOfAnyExcept((byte)0xEE);

            Assert.False(result);
            Assert.Equal(0, bytesWritten);
            Assert.Equal(-1, firstChanged);
        }
    }

    [Fact]
    public void TryEncodeUtf8_UndefinedFormat_ThrowsBeforeWriting()
    {
        var destination = new byte[16];
        destination.AsSpan().Fill(0xEE);
        byte[] bytes = [1, 2, 3];

        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            BinaryTextEncoding.TryEncodeUtf8(bytes, (BinaryTextFormat)42, destination, out _)
        );

        var firstChanged = destination.AsSpan().IndexOfAnyExcept((byte)0xEE);

        Assert.Equal("format", exception.ParamName);
        Assert.Equal(-1, firstChanged);
    }

    [Theory]
    [MemberData(nameof(Formats))]
    public void TryEncodeUtf8_BytesTooLongToEncode_ThrowsArgumentOutOfRangeException(
        BinaryTextFormat format
    )
    {
        var tooLong = TooLongToEncode(format);
        var destination = new byte[4];

        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
        {
            ref var noElement = ref Unsafe.NullRef<byte>();
            var bytes = MemoryMarshal.CreateReadOnlySpan(ref noElement, tooLong);
            BinaryTextEncoding.TryEncodeUtf8(bytes, format, destination, out _);
        });

        Assert.Equal("bytes", exception.ParamName);
    }

    #endregion

    #region TryDecodeUtf8 Tests

    [Theory]
    [MemberData(nameof(Formats))]
    public void TryDecodeUtf8_EveryLengthUpTo256_WritesWhatRentDecodedReturns(
        BinaryTextFormat format
    )
    {
        for (var length = 0; length <= 256; length++)
        {
            var bytes = RandomNumberGenerator.GetBytes(length);
            using var encoded = BinaryTextEncoding.RentEncoded(
                bytes,
                format,
                isSensitive: false,
                out Span<char> text
            );
            var textString = text.ToString();
            var utf8Text = Encoding.UTF8.GetBytes(textString);
            var destination = new byte[length];
            destination.AsSpan().Fill(0xEE);

            var result = BinaryTextEncoding.TryDecodeUtf8(
                utf8Text,
                format,
                destination,
                out var written
            );

            Assert.True(result);
            Assert.Equal(length, written);
            Assert.Equal(bytes, destination);
        }
    }

    [Theory]
    [MemberData(nameof(Formats))]
    public void TryDecodeUtf8_EveryTextUpToFourCharacters_MatchesRentDecoded(
        BinaryTextFormat format
    )
    {
        foreach (var text in TextsUpToFourCharacters())
        {
            var utf8Text = Encoding.UTF8.GetBytes(text);
            var accepts = RentDecodedAccepts(text, format);
            if (!accepts)
            {
                Assert.Throws<FormatException>(() =>
                    BinaryTextEncoding.TryDecodeUtf8(utf8Text, format, new byte[4], out _)
                );
                continue;
            }

            using var owner = BinaryTextEncoding.RentDecoded(
                text,
                format,
                isSensitive: false,
                out Span<byte> expected
            );
            var destination = new byte[expected.Length];
            destination.AsSpan().Fill(0xEE);

            var result = BinaryTextEncoding.TryDecodeUtf8(
                utf8Text,
                format,
                destination,
                out var written
            );

            var isEqual = expected.SequenceEqual(destination);

            Assert.True(result, text);
            Assert.True(
                written == expected.Length,
                $"{text}: wrote {written}, expected {expected.Length}"
            );
            Assert.True(isEqual, text);
        }
    }

    [Theory]
    [MemberData(nameof(LenientTexts))]
    public void TryDecodeUtf8_LenientText_WritesWhatRentDecodedReturns(
        string text,
        BinaryTextFormat format
    )
    {
        using var owner = BinaryTextEncoding.RentDecoded(
            text,
            format,
            isSensitive: false,
            out Span<byte> expected
        );
        var utf8Text = Encoding.UTF8.GetBytes(text);
        var destination = new byte[expected.Length];
        destination.AsSpan().Fill(0xEE);

        var result = BinaryTextEncoding.TryDecodeUtf8(
            utf8Text,
            format,
            destination,
            out var written
        );

        var isEqual = expected.SequenceEqual(destination);

        Assert.True(result);
        Assert.Equal(expected.Length, written);
        Assert.True(isEqual);
    }

    [Theory]
    [MemberData(nameof(Formats))]
    public void TryDecodeUtf8_DestinationOneShort_ReturnsFalseAndWritesNothing(
        BinaryTextFormat format
    )
    {
        for (var length = 1; length <= 64; length++)
        {
            var bytes = RandomNumberGenerator.GetBytes(length);
            using var encoded = BinaryTextEncoding.RentEncoded(
                bytes,
                format,
                isSensitive: false,
                out Span<char> text
            );
            var textString = text.ToString();
            var utf8Text = Encoding.UTF8.GetBytes(textString);
            var destination = new byte[length - 1];
            destination.AsSpan().Fill(0xEE);

            var result = BinaryTextEncoding.TryDecodeUtf8(
                utf8Text,
                format,
                destination,
                out var written
            );

            var firstChanged = destination.AsSpan().IndexOfAnyExcept((byte)0xEE);

            Assert.False(result);
            Assert.Equal(0, written);
            Assert.Equal(-1, firstChanged);
        }
    }

    [Theory]
    [MemberData(nameof(InvalidTextsAndMessages))]
    public void TryDecodeUtf8_InvalidText_ThrowsTheFormatsMessageAndZeroesTheDestination(
        string text,
        BinaryTextFormat format,
        string expectedMessage
    )
    {
        var utf8Text = Encoding.UTF8.GetBytes(text);
        var destination = new byte[64];
        destination.AsSpan().Fill(0xEE);

        var exception = Assert.Throws<FormatException>(() =>
            BinaryTextEncoding.TryDecodeUtf8(utf8Text, format, destination, out _)
        );

        var firstNonZero = destination.AsSpan().IndexOfAnyExcept((byte)0);

        Assert.Equal(expectedMessage, exception.Message);
        Assert.Equal(-1, firstNonZero);
    }

    [Fact]
    public void TryDecodeUtf8_UndefinedFormat_ThrowsBeforeWriting()
    {
        var destination = new byte[16];
        destination.AsSpan().Fill(0xEE);

        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            BinaryTextEncoding.TryDecodeUtf8("AAAA"u8, (BinaryTextFormat)42, destination, out _)
        );

        var firstChanged = destination.AsSpan().IndexOfAnyExcept((byte)0xEE);

        Assert.Equal("format", exception.ParamName);
        Assert.Equal(-1, firstChanged);
    }

    [Fact]
    public void TryDecodeUtf8_ValidText_ReturnsTheZeroedRental()
    {
        SecureMemoryPool<char>.Shared.MemoryQueue.Clear();
        var destination = new byte[3];

        var result = BinaryTextEncoding.TryDecodeUtf8(
            "-_8B"u8,
            BinaryTextFormat.Base64UrlStrict,
            destination,
            out _
        );

        Assert.True(result);
        var isReturned = SecureMemoryPool<char>.Shared.MemoryQueue.TryPeek(out var page);
        Assert.True(isReturned);
        Assert.NotNull(page);
        Span<char> pageChars = page;
        var firstChanged = pageChars.IndexOfAnyExcept('\0');
        Assert.Equal(-1, firstChanged);
    }

    #endregion

    #region WriteEncodedUtf8 Tests

    [Theory]
    [MemberData(nameof(Formats))]
    public void WriteEncodedUtf8_EveryLengthUpTo256_AppendsWhatRentEncodedReturns(
        BinaryTextFormat format
    )
    {
        for (var length = 0; length <= 256; length++)
        {
            var bytes = RandomNumberGenerator.GetBytes(length);
            using var owner = BinaryTextEncoding.RentEncoded(
                bytes,
                format,
                isSensitive: false,
                out Span<char> text
            );
            var expected = text.ToString();
            var writer = new ArrayBufferWriter<byte>();
            writer.Write("xy"u8);

            var count = BinaryTextEncoding.WriteEncodedUtf8(bytes, format, writer);

            var prefix = writer.WrittenSpan[..2].ToArray();
            var written = Encoding.ASCII.GetString(writer.WrittenSpan[2..]);
            byte[] expectedPrefix = [(byte)'x', (byte)'y'];
            Assert.Equal(expected.Length, count);
            Assert.Equal(expectedPrefix, prefix);
            Assert.Equal(expected, written);
        }
    }

    [Theory]
    [MemberData(nameof(FormatsAndLengths))]
    public void WriteEncodedUtf8_SpanWithRefStructWriter_AppendsWhatRentEncodedReturns(
        BinaryTextFormat format,
        int length
    )
    {
        var bytes = RandomNumberGenerator.GetBytes(length);

        using var owner = BinaryTextEncoding.RentEncoded(
            bytes,
            format,
            isSensitive: false,
            out Span<char> text
        );

        var expected = text.ToString();
        Span<byte> buffer = new byte[256];
        var writer = new FixedSpanBufferWriter<byte>(buffer);
        var prefixSpan = writer.GetSpan(2);
        var prefixBytes = "xy"u8;
        prefixBytes.CopyTo(prefixSpan);
        writer.Advance(2);

        var count = BinaryTextEncoding.WriteEncodedUtf8(bytes, format, ref writer);

        var prefix = writer.WrittenSpan[..2].ToArray();
        var written = Encoding.ASCII.GetString(writer.WrittenSpan[2..]);
        byte[] expectedPrefix = [(byte)'x', (byte)'y'];
        Assert.Equal(expected.Length, count);
        Assert.Equal(expectedPrefix, prefix);
        Assert.Equal(expected, written);
    }

    [Fact]
    public void WriteEncodedUtf8_CallsGetSpanAndAdvanceOnce()
    {
        var writer = new RecordingBufferWriter<byte>();

        BinaryTextEncoding.WriteEncodedUtf8([0xFB, 0xFF, 0x01], BinaryTextFormat.HexUpper, writer);

        Assert.Equal(1, writer.GetSpanCount);
        Assert.Equal(1, writer.AdvanceCount);
    }

    [Fact]
    public void WriteEncodedUtf8_NullWriter_ThrowsArgumentNullException()
    {
        var exception = Assert.Throws<ArgumentNullException>(() =>
            BinaryTextEncoding.WriteEncodedUtf8(
                [0xFB, 0xFF, 0x01],
                BinaryTextFormat.HexUpper,
                null!
            )
        );

        Assert.Equal("writer", exception.ParamName);
    }

    [Fact]
    public void WriteEncodedUtf8_NullRefWriter_ThrowsArgumentNullException()
    {
        IBufferWriter<byte> writer = null!;
        byte[] bytes = [0xFB, 0xFF, 0x01];

        var exception = Assert.Throws<ArgumentNullException>(() =>
            BinaryTextEncoding.WriteEncodedUtf8(bytes, BinaryTextFormat.HexUpper, ref writer)
        );

        Assert.Equal("writer", exception.ParamName);
    }

    [Fact]
    public void WriteEncodedUtf8_UndefinedFormat_ThrowsBeforeGetSpan()
    {
        var writer = new RecordingBufferWriter<byte>();

        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            BinaryTextEncoding.WriteEncodedUtf8([0xFB, 0xFF, 0x01], (BinaryTextFormat)42, writer)
        );

        Assert.Equal("format", exception.ParamName);
        Assert.Equal(0, writer.GetSpanCount);
    }

    [Fact]
    public void WriteEncodedUtf8_UndefinedFormatWithStructWriter_ThrowsBeforeGetSpan()
    {
        var buffer = new byte[16];
        var writer = new ArrayStructWriter<byte>(buffer);
        byte[] bytes = [0xFB, 0xFF, 0x01];

        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            BinaryTextEncoding.WriteEncodedUtf8(bytes, (BinaryTextFormat)42, ref writer)
        );

        Assert.Equal("format", exception.ParamName);
        Assert.Equal(0, writer.GetSpanCount);
    }

    [Theory]
    [MemberData(nameof(Formats))]
    public void WriteEncodedUtf8_BytesTooLongToEncode_ThrowsArgumentOutOfRangeException(
        BinaryTextFormat format
    )
    {
        var tooLong = TooLongToEncode(format);
        var writer = new ArrayBufferWriter<byte>();

        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
        {
            ref var noElement = ref Unsafe.NullRef<byte>();
            var bytes = MemoryMarshal.CreateReadOnlySpan(ref noElement, tooLong);
            BinaryTextEncoding.WriteEncodedUtf8(bytes, format, writer);
        });

        Assert.Equal("bytes", exception.ParamName);
        Assert.Equal(0, writer.WrittenCount);
    }

    #endregion

    #region WriteDecodedUtf8 Tests

    [Theory]
    [MemberData(nameof(Formats))]
    public void WriteDecodedUtf8_EveryLengthUpTo256_AppendsWhatRentDecodedReturns(
        BinaryTextFormat format
    )
    {
        for (var length = 0; length <= 256; length++)
        {
            var source = RandomNumberGenerator.GetBytes(length);
            using var encodedOwner = BinaryTextEncoding.RentEncoded(
                source,
                format,
                isSensitive: false,
                out Span<char> encoded
            );
            var text = encoded.ToString();
            var utf8Text = Encoding.UTF8.GetBytes(text);
            using var owner = BinaryTextEncoding.RentDecoded(
                text,
                format,
                isSensitive: false,
                out Span<byte> bytes
            );
            var expected = bytes.ToArray();
            var writer = new ArrayBufferWriter<byte>();
            writer.Write("xy"u8);

            var count = BinaryTextEncoding.WriteDecodedUtf8(utf8Text, format, writer);

            var prefix = writer.WrittenSpan[..2].ToArray();
            var decoded = writer.WrittenSpan[2..].ToArray();
            byte[] expectedPrefix = [(byte)'x', (byte)'y'];
            Assert.Equal(expected.Length, count);
            Assert.Equal(expectedPrefix, prefix);
            Assert.Equal(expected, decoded);
        }
    }

    [Theory]
    [MemberData(nameof(FormatsAndLengths))]
    public void WriteDecodedUtf8_SpanWithRefStructWriter_AppendsWhatRentDecodedReturns(
        BinaryTextFormat format,
        int length
    )
    {
        var source = RandomNumberGenerator.GetBytes(length);

        using var encodedOwner = BinaryTextEncoding.RentEncoded(
            source,
            format,
            isSensitive: false,
            out Span<char> encoded
        );

        var text = encoded.ToString();
        var utf8Text = Encoding.UTF8.GetBytes(text);

        using var owner = BinaryTextEncoding.RentDecoded(
            text,
            format,
            isSensitive: false,
            out Span<byte> bytes
        );

        var expected = bytes.ToArray();
        Span<byte> buffer = new byte[256];
        var writer = new FixedSpanBufferWriter<byte>(buffer);
        var prefixSpan = writer.GetSpan(2);
        var prefixBytes = "xy"u8;
        prefixBytes.CopyTo(prefixSpan);
        writer.Advance(2);

        var count = BinaryTextEncoding.WriteDecodedUtf8(utf8Text, format, ref writer);

        var prefix = writer.WrittenSpan[..2].ToArray();
        var decoded = writer.WrittenSpan[2..].ToArray();
        byte[] expectedPrefix = [(byte)'x', (byte)'y'];
        Assert.Equal(expected.Length, count);
        Assert.Equal(expectedPrefix, prefix);
        Assert.Equal(expected, decoded);
    }

    [Fact]
    public void WriteDecodedUtf8_CallsGetSpanAndAdvanceOnce()
    {
        var writer = new RecordingBufferWriter<byte>();

        BinaryTextEncoding.WriteDecodedUtf8("FBFF01"u8, BinaryTextFormat.HexUpper, writer);

        Assert.Equal(1, writer.GetSpanCount);
        Assert.Equal(1, writer.AdvanceCount);
    }

    [Fact]
    public void WriteDecodedUtf8_NullWriter_ThrowsArgumentNullException()
    {
        var exception = Assert.Throws<ArgumentNullException>(() =>
            BinaryTextEncoding.WriteDecodedUtf8("FBFF01"u8, BinaryTextFormat.HexUpper, null!)
        );

        Assert.Equal("writer", exception.ParamName);
    }

    [Fact]
    public void WriteDecodedUtf8_NullRefWriter_ThrowsArgumentNullException()
    {
        IBufferWriter<byte> writer = null!;

        var exception = Assert.Throws<ArgumentNullException>(() =>
            BinaryTextEncoding.WriteDecodedUtf8("FBFF01"u8, BinaryTextFormat.HexUpper, ref writer)
        );

        Assert.Equal("writer", exception.ParamName);
    }

    [Fact]
    public void WriteDecodedUtf8_UndefinedFormat_ThrowsBeforeGetSpan()
    {
        var writer = new RecordingBufferWriter<byte>();

        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            BinaryTextEncoding.WriteDecodedUtf8("FBFF01"u8, (BinaryTextFormat)42, writer)
        );

        Assert.Equal("format", exception.ParamName);
        Assert.Equal(0, writer.GetSpanCount);
    }

    [Fact]
    public void WriteDecodedUtf8_UndefinedFormatWithStructWriter_ThrowsBeforeGetSpan()
    {
        var buffer = new byte[16];
        var writer = new ArrayStructWriter<byte>(buffer);

        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            BinaryTextEncoding.WriteDecodedUtf8("FBFF01"u8, (BinaryTextFormat)42, ref writer)
        );

        Assert.Equal("format", exception.ParamName);
        Assert.Equal(0, writer.GetSpanCount);
    }

    [Theory]
    [MemberData(nameof(InvalidTextsAndMessages))]
    public void WriteDecodedUtf8_InvalidText_ThrowsTheFormatsMessageAndLeavesNothingInTheWriter(
        string text,
        BinaryTextFormat format,
        string expectedMessage
    )
    {
        var utf8Text = Encoding.UTF8.GetBytes(text);
        var buffer = new byte[64];
        Array.Fill(buffer, (byte)0xEE);
        var writer = new FixedMemoryBufferWriter<byte>(buffer);
        writer.Write("xy"u8);

        var exception = Assert.Throws<FormatException>(() =>
            BinaryTextEncoding.WriteDecodedUtf8(utf8Text, format, writer)
        );

        Assert.Equal(expectedMessage, exception.Message);
        Assert.Equal(2, writer.WrittenCount);
        var prefix = buffer[..2];
        var firstNonZero = buffer.AsSpan(2).IndexOfAnyExcept((byte)0);
        byte[] expectedPrefix = [(byte)'x', (byte)'y'];
        Assert.Equal(expectedPrefix, prefix);
        Assert.Equal(-1, firstNonZero);
    }

    #endregion

    #region EncodeToString Tests

    [Fact]
    public void EncodeToString_Base32_ReturnsTheUnpaddedRfc4648Text()
    {
        // The SHA-1 secret of RFC 6238 appendix B, and its Base32 text with no padding.
        var bytes = "12345678901234567890"u8;

        var result = BinaryTextEncoding.EncodeToString(bytes, BinaryTextFormat.Base32);

        Assert.Equal("GEZDGNBVGY3TQOJQGEZDGNBVGY3TQOJQ", result);
    }

    [Theory]
    [MemberData(nameof(Formats))]
    public void EncodeToString_EveryLengthUpTo256_ReturnsWhatRentEncodedReturns(
        BinaryTextFormat format
    )
    {
        for (var length = 0; length <= 256; length++)
        {
            var bytes = RandomNumberGenerator.GetBytes(length);
            using var owner = BinaryTextEncoding.RentEncoded(
                bytes,
                format,
                isSensitive: false,
                out Span<char> expected
            );

            var result = BinaryTextEncoding.EncodeToString(bytes, format);
            var expectedText = expected.ToString();

            Assert.Equal(expectedText, result);
        }
    }

    [Fact]
    public void EncodeToString_UndefinedFormat_ThrowsArgumentOutOfRangeException()
    {
        byte[] bytes = [1, 2, 3];

        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            BinaryTextEncoding.EncodeToString(bytes, (BinaryTextFormat)42)
        );

        Assert.Equal("format", exception.ParamName);
    }

    [Theory]
    [MemberData(nameof(Formats))]
    public void EncodeToString_BytesTooLongToEncode_ThrowsArgumentOutOfRangeException(
        BinaryTextFormat format
    )
    {
        var tooLong = TooLongToEncode(format);

        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
        {
            ref var noElement = ref Unsafe.NullRef<byte>();
            var bytes = MemoryMarshal.CreateReadOnlySpan(ref noElement, tooLong);
            BinaryTextEncoding.EncodeToString(bytes, format);
        });

        Assert.Equal("bytes", exception.ParamName);
    }

    #endregion

    #region CreateRandomString Tests

    [Theory]
    [MemberData(nameof(FormatsAndLengths))]
    public void CreateRandomString_EveryFormatAndLength_ReturnsTheTextOfThatManyBytes(
        BinaryTextFormat format,
        int byteCount
    )
    {
        var expectedLength = BinaryTextEncoding.GetEncodedLength(byteCount, format);

        var result = BinaryTextEncoding.CreateRandomString(byteCount, format);

        var decoded = BinaryTextEncoding.DecodeToArray(result, format);
        var encodedAgain = BinaryTextEncoding.EncodeToString(decoded, format);
        Assert.Equal(expectedLength, result.Length);
        Assert.Equal(byteCount, decoded.Length);
        Assert.Equal(encodedAgain, result);
    }

    [Fact]
    public void CreateRandomString_TwoCalls_ReturnDifferentText()
    {
        var first = BinaryTextEncoding.CreateRandomString(32, BinaryTextFormat.Base64Url);

        var second = BinaryTextEncoding.CreateRandomString(32, BinaryTextFormat.Base64Url);

        Assert.NotEqual(first, second);
    }

    [Fact]
    public void CreateRandomString_ValidArguments_ReturnsTheZeroedRental()
    {
        SecureMemoryPool<byte>.Shared.MemoryQueue.Clear();

        var result = BinaryTextEncoding.CreateRandomString(32, BinaryTextFormat.HexLower);

        Assert.Equal(64, result.Length);
        var isReturned = SecureMemoryPool<byte>.Shared.MemoryQueue.TryPeek(out var page);
        Assert.True(isReturned);
        Assert.NotNull(page);
        Span<byte> pageBytes = page;
        var firstChanged = pageBytes.IndexOfAnyExcept((byte)0);
        Assert.Equal(-1, firstChanged);
    }

    [Fact]
    public void CreateRandomString_NegativeByteCount_ThrowsArgumentOutOfRangeException()
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            BinaryTextEncoding.CreateRandomString(-1, BinaryTextFormat.Base64Url)
        );

        Assert.Equal("byteCount", exception.ParamName);
    }

    [Fact]
    public void CreateRandomString_UndefinedFormat_ThrowsArgumentOutOfRangeException()
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            BinaryTextEncoding.CreateRandomString(16, (BinaryTextFormat)42)
        );

        Assert.Equal("format", exception.ParamName);
    }

    [Theory]
    [MemberData(nameof(Formats))]
    public void CreateRandomString_ByteCountTooLongToEncode_ThrowsArgumentOutOfRangeException(
        BinaryTextFormat format
    )
    {
        var tooLong = TooLongToEncode(format);

        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            BinaryTextEncoding.CreateRandomString(tooLong, format)
        );

        Assert.Equal("byteCount", exception.ParamName);
    }

    #endregion

    #region CreateRandomSecret Tests

    [Theory]
    [MemberData(nameof(FormatsAndLengths))]
    public void CreateRandomSecret_EveryFormatAndLength_ReturnsTheTextOfThatManyBytes(
        BinaryTextFormat format,
        int byteCount
    )
    {
        var expectedLength = BinaryTextEncoding.GetEncodedLength(byteCount, format);

        using var result = BinaryTextEncoding.CreateRandomSecret(byteCount, format);

        var text = result.Reveal();
        var isValid = BinaryTextEncoding.IsValid(text, format);
        var decoded = BinaryTextEncoding.DecodeToArray(text, format);
        Assert.Equal(expectedLength, result.Length);
        Assert.True(isValid);
        Assert.Equal(byteCount, decoded.Length);
    }

    [Fact]
    public void CreateRandomSecret_TwoCalls_ReturnDifferentText()
    {
        using var first = BinaryTextEncoding.CreateRandomSecret(32, BinaryTextFormat.Base64Url);

        using var second = BinaryTextEncoding.CreateRandomSecret(32, BinaryTextFormat.Base64Url);

        var secondText = second.Reveal();

        var isEqual = first.FixedTimeEquals(secondText);
        Assert.False(isEqual);
    }

    [Fact]
    public void CreateRandomSecret_Disposed_ReturnsTheZeroedBytesRental()
    {
        SecureMemoryPool<byte>.Shared.MemoryQueue.Clear();

        var result = BinaryTextEncoding.CreateRandomSecret(32, BinaryTextFormat.HexLower);
        result.Dispose();

        var isReturned = SecureMemoryPool<byte>.Shared.MemoryQueue.TryPeek(out var page);
        Assert.True(isReturned);
        Assert.NotNull(page);
        Span<byte> bytes = page;
        var firstChanged = bytes.IndexOfAnyExcept((byte)0);
        Assert.Equal(-1, firstChanged);
    }

    [Fact]
    public void CreateRandomSecret_Disposed_ReturnsTheZeroedTextRental()
    {
        SecureMemoryPool<char>.Shared.MemoryQueue.Clear();

        var result = BinaryTextEncoding.CreateRandomSecret(32, BinaryTextFormat.HexLower);
        var length = result.Length;
        result.Dispose();

        Assert.Equal(64, length);
        var isReturned = SecureMemoryPool<char>.Shared.MemoryQueue.TryPeek(out var page);
        Assert.True(isReturned);
        Assert.NotNull(page);
        Span<char> text = page;
        var firstChanged = text.IndexOfAnyExcept('\0');
        Assert.Equal(-1, firstChanged);
    }

    [Fact]
    public void CreateRandomSecret_FillThrows_DisposesTheTextAndZeroesTheBytes()
    {
        SecureMemoryPool<byte>.Shared.MemoryQueue.Clear();
        using var textPool = new ShortMemoryPool();

        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            BinaryTextEncoding.CreateRandomSecret(32, BinaryTextFormat.HexLower, textPool)
        );

        Assert.Null(exception.ParamName);
        Assert.True(textPool.IsOwnerDisposed);
        var isReturned = SecureMemoryPool<byte>.Shared.MemoryQueue.TryPeek(out var page);
        Assert.True(isReturned);
        Assert.NotNull(page);
        Span<byte> pageBytes = page;
        var firstChanged = pageBytes.IndexOfAnyExcept((byte)0);
        Assert.Equal(-1, firstChanged);
    }

    [Fact]
    public void CreateRandomSecret_NegativeByteCount_ThrowsArgumentOutOfRangeException()
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            BinaryTextEncoding.CreateRandomSecret(-1, BinaryTextFormat.Base64Url)
        );

        Assert.Equal("byteCount", exception.ParamName);
    }

    [Fact]
    public void CreateRandomSecret_UndefinedFormat_ThrowsArgumentOutOfRangeException()
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            BinaryTextEncoding.CreateRandomSecret(16, (BinaryTextFormat)42)
        );

        Assert.Equal("format", exception.ParamName);
    }

    [Theory]
    [MemberData(nameof(Formats))]
    public void CreateRandomSecret_ByteCountTooLongToEncode_ThrowsArgumentOutOfRangeException(
        BinaryTextFormat format
    )
    {
        var tooLong = TooLongToEncode(format);

        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            BinaryTextEncoding.CreateRandomSecret(tooLong, format)
        );

        Assert.Equal("byteCount", exception.ParamName);
    }

    #endregion

    #region TryCreateRandom Tests

    [Theory]
    [MemberData(nameof(FormatsAndLengths))]
    public void TryCreateRandom_EveryFormatAndLength_WritesTheTextOfThatManyBytes(
        BinaryTextFormat format,
        int byteCount
    )
    {
        var expectedLength = BinaryTextEncoding.GetEncodedLength(byteCount, format);
        var destination = new char[expectedLength + 1];
        destination.AsSpan().Fill('x');

        var result = BinaryTextEncoding.TryCreateRandom(
            byteCount,
            format,
            destination,
            out var charsWritten
        );

        var text = destination.AsSpan(0, charsWritten);
        var isValid = BinaryTextEncoding.IsValid(text, format);
        var decoded = BinaryTextEncoding.DecodeToArray(text, format);
        Assert.True(result);
        Assert.Equal(expectedLength, charsWritten);
        Assert.True(isValid);
        Assert.Equal(byteCount, decoded.Length);
        Assert.Equal('x', destination[expectedLength]);
    }

    [Fact]
    public void TryCreateRandom_TwoCalls_WriteDifferentText()
    {
        var first = new char[43];
        var second = new char[43];

        var isFirstWritten = BinaryTextEncoding.TryCreateRandom(
            32,
            BinaryTextFormat.Base64Url,
            first,
            out _
        );
        var isSecondWritten = BinaryTextEncoding.TryCreateRandom(
            32,
            BinaryTextFormat.Base64Url,
            second,
            out _
        );

        Assert.True(isFirstWritten);
        Assert.True(isSecondWritten);
        Assert.NotEqual(first, second);
    }

    [Fact]
    public void TryCreateRandom_ValidArguments_ReturnsTheZeroedRental()
    {
        SecureMemoryPool<byte>.Shared.MemoryQueue.Clear();
        var destination = new char[64];

        var result = BinaryTextEncoding.TryCreateRandom(
            32,
            BinaryTextFormat.HexLower,
            destination,
            out var charsWritten
        );

        Assert.True(result);
        Assert.Equal(64, charsWritten);
        var isReturned = SecureMemoryPool<byte>.Shared.MemoryQueue.TryPeek(out var page);
        Assert.True(isReturned);
        Assert.NotNull(page);
        Span<byte> pageBytes = page;
        var firstChanged = pageBytes.IndexOfAnyExcept((byte)0);
        Assert.Equal(-1, firstChanged);
    }

    [Theory]
    [MemberData(nameof(Formats))]
    public void TryCreateRandom_DestinationOneShort_ReturnsFalseAndRentsNothing(
        BinaryTextFormat format
    )
    {
        SecureMemoryPool<byte>.Shared.MemoryQueue.Clear();
        var encodedLength = BinaryTextEncoding.GetEncodedLength(32, format);
        var destination = new char[encodedLength - 1];
        destination.AsSpan().Fill('x');

        var result = BinaryTextEncoding.TryCreateRandom(
            32,
            format,
            destination,
            out var charsWritten
        );

        var firstChanged = destination.AsSpan().IndexOfAnyExcept('x');
        var isRented = SecureMemoryPool<byte>.Shared.MemoryQueue.TryPeek(out _);
        Assert.False(result);
        Assert.Equal(0, charsWritten);
        Assert.Equal(-1, firstChanged);
        Assert.False(isRented);
    }

    [Fact]
    public void TryCreateRandom_NegativeByteCount_ThrowsArgumentOutOfRangeException()
    {
        var destination = new char[16];

        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            BinaryTextEncoding.TryCreateRandom(-1, BinaryTextFormat.Base64Url, destination, out _)
        );

        Assert.Equal("byteCount", exception.ParamName);
    }

    [Fact]
    public void TryCreateRandom_UndefinedFormat_ThrowsBeforeWriting()
    {
        var destination = new char[64];
        destination.AsSpan().Fill('x');

        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            BinaryTextEncoding.TryCreateRandom(16, (BinaryTextFormat)42, destination, out _)
        );

        var firstChanged = destination.AsSpan().IndexOfAnyExcept('x');
        Assert.Equal("format", exception.ParamName);
        Assert.Equal(-1, firstChanged);
    }

    [Theory]
    [MemberData(nameof(Formats))]
    public void TryCreateRandom_ByteCountTooLongToEncode_ThrowsArgumentOutOfRangeException(
        BinaryTextFormat format
    )
    {
        var tooLong = TooLongToEncode(format);
        var destination = new char[4];

        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            BinaryTextEncoding.TryCreateRandom(tooLong, format, destination, out _)
        );

        Assert.Equal("byteCount", exception.ParamName);
    }

    #endregion

    #region TryCreateRandomUtf8 Tests

    [Theory]
    [MemberData(nameof(FormatsAndLengths))]
    public void TryCreateRandomUtf8_EveryFormatAndLength_WritesTheTextOfThatManyBytes(
        BinaryTextFormat format,
        int byteCount
    )
    {
        var expectedLength = BinaryTextEncoding.GetEncodedLength(byteCount, format);
        var utf8Destination = new byte[expectedLength + 1];
        utf8Destination.AsSpan().Fill((byte)'x');

        var result = BinaryTextEncoding.TryCreateRandomUtf8(
            byteCount,
            format,
            utf8Destination,
            out var bytesWritten
        );

        var utf8Text = utf8Destination.AsSpan(0, bytesWritten);
        var isValid = BinaryTextEncoding.IsValidUtf8(utf8Text, format);
        var text = Encoding.UTF8.GetString(utf8Text);
        var decoded = BinaryTextEncoding.DecodeToArray(text, format);
        Assert.True(result);
        Assert.Equal(expectedLength, bytesWritten);
        Assert.True(isValid);
        Assert.Equal(byteCount, decoded.Length);
        Assert.Equal((byte)'x', utf8Destination[expectedLength]);
    }

    [Fact]
    public void TryCreateRandomUtf8_TwoCalls_WriteDifferentText()
    {
        var first = new byte[43];
        var second = new byte[43];

        var isFirstWritten = BinaryTextEncoding.TryCreateRandomUtf8(
            32,
            BinaryTextFormat.Base64Url,
            first,
            out _
        );
        var isSecondWritten = BinaryTextEncoding.TryCreateRandomUtf8(
            32,
            BinaryTextFormat.Base64Url,
            second,
            out _
        );

        Assert.True(isFirstWritten);
        Assert.True(isSecondWritten);
        Assert.NotEqual(first, second);
    }

    [Fact]
    public void TryCreateRandomUtf8_ValidArguments_ReturnsTheZeroedRental()
    {
        SecureMemoryPool<byte>.Shared.MemoryQueue.Clear();
        var utf8Destination = new byte[64];

        var result = BinaryTextEncoding.TryCreateRandomUtf8(
            32,
            BinaryTextFormat.HexUpper,
            utf8Destination,
            out var bytesWritten
        );

        Assert.True(result);
        Assert.Equal(64, bytesWritten);
        var isReturned = SecureMemoryPool<byte>.Shared.MemoryQueue.TryPeek(out var page);
        Assert.True(isReturned);
        Assert.NotNull(page);
        Span<byte> pageBytes = page;
        var firstChanged = pageBytes.IndexOfAnyExcept((byte)0);
        Assert.Equal(-1, firstChanged);
    }

    [Theory]
    [MemberData(nameof(Formats))]
    public void TryCreateRandomUtf8_DestinationOneShort_ReturnsFalseAndRentsNothing(
        BinaryTextFormat format
    )
    {
        SecureMemoryPool<byte>.Shared.MemoryQueue.Clear();
        var encodedLength = BinaryTextEncoding.GetEncodedLength(32, format);
        var utf8Destination = new byte[encodedLength - 1];
        utf8Destination.AsSpan().Fill((byte)'x');

        var result = BinaryTextEncoding.TryCreateRandomUtf8(
            32,
            format,
            utf8Destination,
            out var bytesWritten
        );

        var firstChanged = utf8Destination.AsSpan().IndexOfAnyExcept((byte)'x');
        var isRented = SecureMemoryPool<byte>.Shared.MemoryQueue.TryPeek(out _);
        Assert.False(result);
        Assert.Equal(0, bytesWritten);
        Assert.Equal(-1, firstChanged);
        Assert.False(isRented);
    }

    [Fact]
    public void TryCreateRandomUtf8_NegativeByteCount_ThrowsArgumentOutOfRangeException()
    {
        var utf8Destination = new byte[16];

        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            BinaryTextEncoding.TryCreateRandomUtf8(
                -1,
                BinaryTextFormat.Base64Url,
                utf8Destination,
                out _
            )
        );

        Assert.Equal("byteCount", exception.ParamName);
    }

    [Fact]
    public void TryCreateRandomUtf8_UndefinedFormat_ThrowsBeforeWriting()
    {
        var utf8Destination = new byte[64];
        utf8Destination.AsSpan().Fill((byte)'x');

        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            BinaryTextEncoding.TryCreateRandomUtf8(16, (BinaryTextFormat)42, utf8Destination, out _)
        );

        var firstChanged = utf8Destination.AsSpan().IndexOfAnyExcept((byte)'x');
        Assert.Equal("format", exception.ParamName);
        Assert.Equal(-1, firstChanged);
    }

    [Theory]
    [MemberData(nameof(Formats))]
    public void TryCreateRandomUtf8_ByteCountTooLongToEncode_ThrowsArgumentOutOfRangeException(
        BinaryTextFormat format
    )
    {
        var tooLong = TooLongToEncode(format);
        var utf8Destination = new byte[4];

        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            BinaryTextEncoding.TryCreateRandomUtf8(tooLong, format, utf8Destination, out _)
        );

        Assert.Equal("byteCount", exception.ParamName);
    }

    #endregion

    #region DecodeToArray Tests

    [Fact]
    public void DecodeToArray_Base32LowercaseText_ReturnsTheBytes()
    {
        var expected = "foobar"u8.ToArray();

        var result = BinaryTextEncoding.DecodeToArray("mzxw6ytboi", BinaryTextFormat.Base32);

        Assert.Equal(expected, result);
    }

    [Theory]
    [MemberData(nameof(Formats))]
    public void DecodeToArray_EveryLengthUpTo256_ReturnsWhatRentDecodedReturns(
        BinaryTextFormat format
    )
    {
        for (var length = 0; length <= 256; length++)
        {
            var bytes = RandomNumberGenerator.GetBytes(length);
            using var encoded = BinaryTextEncoding.RentEncoded(
                bytes,
                format,
                isSensitive: false,
                out Span<char> text
            );
            using var owner = BinaryTextEncoding.RentDecoded(
                text,
                format,
                isSensitive: false,
                out Span<byte> expected
            );

            var result = BinaryTextEncoding.DecodeToArray(text, format);
            var isEqual = expected.SequenceEqual(result);

            Assert.True(isEqual);
            Assert.Equal(bytes, result);
        }
    }

    [Theory]
    [MemberData(nameof(LenientTexts))]
    public void DecodeToArray_LenientText_ReturnsWhatRentDecodedReturns(
        string text,
        BinaryTextFormat format
    )
    {
        using var owner = BinaryTextEncoding.RentDecoded(
            text,
            format,
            isSensitive: false,
            out Span<byte> expected
        );

        var result = BinaryTextEncoding.DecodeToArray(text, format);
        var isEqual = expected.SequenceEqual(result);

        Assert.True(isEqual);
    }

    [Theory]
    [MemberData(nameof(InvalidTextsAndMessages))]
    public void DecodeToArray_InvalidText_ThrowsTheFormatsMessage(
        string text,
        BinaryTextFormat format,
        string expectedMessage
    )
    {
        var exception = Assert.Throws<FormatException>(() =>
            BinaryTextEncoding.DecodeToArray(text, format)
        );

        Assert.Equal(expectedMessage, exception.Message);
    }

    [Fact]
    public void DecodeToArray_UndefinedFormat_ThrowsArgumentOutOfRangeException()
    {
        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            BinaryTextEncoding.DecodeToArray("AAAA", (BinaryTextFormat)42)
        );

        Assert.Equal("format", exception.ParamName);
    }

    #endregion

    private struct ArrayStructWriter<T>(T[] buffer) : IBufferWriter<T>
    {
        public int WrittenCount { get; private set; }

        public int GetSpanCount { get; private set; }

        public int AdvanceCount { get; private set; }

        public void Advance(int count)
        {
            AdvanceCount++;
            WrittenCount += count;
        }

        public Memory<T> GetMemory(int sizeHint = 0) => throw new NotSupportedException();

        public Span<T> GetSpan(int sizeHint = 0)
        {
            GetSpanCount++;
            return buffer.AsSpan(WrittenCount);
        }
    }

    private sealed class RecordingBufferWriter<T> : IBufferWriter<T>
    {
        private readonly ArrayBufferWriter<T> _inner = new();

        public int GetSpanCount { get; private set; }

        public int AdvanceCount { get; private set; }

        public void Advance(int count)
        {
            AdvanceCount++;
            _inner.Advance(count);
        }

        public Memory<T> GetMemory(int sizeHint = 0) => throw new NotSupportedException();

        public Span<T> GetSpan(int sizeHint = 0)
        {
            GetSpanCount++;
            return _inner.GetSpan(sizeHint);
        }
    }

    private sealed class ShortMemoryPool : MemoryPool<char>
    {
        public bool IsOwnerDisposed { get; private set; }

        public override int MaxBufferSize => int.MaxValue;

        public override IMemoryOwner<char> Rent(int minBufferSize = -1) => new Owner(this);

        protected override void Dispose(bool disposing) { }

        private sealed class Owner(ShortMemoryPool pool) : IMemoryOwner<char>
        {
            public Memory<char> Memory { get; } = new char[1];

            public void Dispose() => pool.IsOwnerDisposed = true;
        }
    }

    private sealed class NoMemoryManager(int length) : MemoryManager<byte>
    {
        public override Span<byte> GetSpan()
        {
            ref var noElement = ref Unsafe.NullRef<byte>();
            return MemoryMarshal.CreateSpan(ref noElement, length);
        }

        public override MemoryHandle Pin(int elementIndex = 0) => throw new NotSupportedException();

        public override void Unpin() => throw new NotSupportedException();

        protected override void Dispose(bool disposing) { }
    }
}
