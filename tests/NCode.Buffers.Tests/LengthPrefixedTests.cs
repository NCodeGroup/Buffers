// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Security.Cryptography;

namespace NCode.Buffers.Tests;

public class LengthPrefixedTests
{
    // A lone high surrogate, which is not valid UTF-16, so strict UTF-8 refuses to encode it.
    private const string InvalidText = "a\uD800b";

    #region GetByteCount Tests

    [Fact]
    public void GetByteCount_String_ReturnsFourPlusTheUtf8ByteCount()
    {
        var count = LengthPrefixed.GetByteCount("caf\u00E9");

        Assert.Equal(9, count);
    }

    [Fact]
    public void GetByteCount_EmptyString_ReturnsFour()
    {
        var count = LengthPrefixed.GetByteCount(ReadOnlySpan<char>.Empty);

        Assert.Equal(4, count);
    }

    [Fact]
    public void GetByteCount_InvalidString_ThrowsArgumentException()
    {
        _ = Assert.ThrowsAny<ArgumentException>(() => LengthPrefixed.GetByteCount(InvalidText));
    }

    [Fact]
    public void GetByteCount_Bytes_ReturnsFourPlusTheLength()
    {
        byte[] value = [1, 2, 3];

        var count = LengthPrefixed.GetByteCount(value);

        Assert.Equal(7, count);
    }

    [Fact]
    public void GetByteCount_EmptyBytes_ReturnsFour()
    {
        var count = LengthPrefixed.GetByteCount(ReadOnlySpan<byte>.Empty);

        Assert.Equal(4, count);
    }

    #endregion

    #region Write Tests

    [Fact]
    public void Write_StringToClassWriter_WritesTheBigEndianLengthThenTheUtf8Bytes()
    {
        using var writer = BufferFactory.CreateContiguousBufferWriter(isSensitive: false);

        var count = LengthPrefixed.Write("caf\u00E9", writer);

        Assert.Equal(9, count);
        byte[] expected = [0, 0, 0, 5, 0x63, 0x61, 0x66, 0xC3, 0xA9];
        var written = writer.WrittenSpan.ToArray();
        Assert.Equal(expected, written);
    }

    [Fact]
    public void Write_StringToRefStructWriter_WritesTheBigEndianLengthThenTheUtf8Bytes()
    {
        Span<byte> buffer = stackalloc byte[16];
        var writer = buffer.GetFixedBufferWriter();

        var count = LengthPrefixed.Write("A256GCM", ref writer);

        Assert.Equal(11, count);
        Assert.Equal(11, writer.WrittenCount);
        var matches = writer.WrittenSpan.SequenceEqual("\0\0\0\u0007A256GCM"u8);
        Assert.True(matches);
    }

    [Fact]
    public void Write_EmptyString_WritesAZeroLength()
    {
        using var writer = BufferFactory.CreateContiguousBufferWriter(isSensitive: false);

        var count = LengthPrefixed.Write(string.Empty, writer);

        Assert.Equal(4, count);
        var written = writer.WrittenSpan.ToArray();
        Assert.Equal([0, 0, 0, 0], written);
    }

    [Fact]
    public void Write_StringAndItsUtf8Bytes_FrameToTheSameBytes()
    {
        const string value = "tenant-\u00E9\u4E2D\U0001F600";
        var bytes = SecureEncoding.UTF8.GetBytes(value);
        using var stringWriter = BufferFactory.CreateContiguousBufferWriter(isSensitive: false);
        using var bytesWriter = BufferFactory.CreateContiguousBufferWriter(isSensitive: false);

        LengthPrefixed.Write(value, stringWriter);
        LengthPrefixed.Write(bytes, bytesWriter);

        var areEqual = stringWriter.WrittenSpan.SequenceEqual(bytesWriter.WrittenSpan);
        Assert.True(areEqual);
    }

    [Fact]
    public void Write_InvalidString_ThrowsArgumentException()
    {
        using var writer = BufferFactory.CreateContiguousBufferWriter(isSensitive: false);

        _ = Assert.ThrowsAny<ArgumentException>(() => LengthPrefixed.Write(InvalidText, writer));
    }

    [Fact]
    public void Write_InvalidString_LeavesTheWriterEmpty()
    {
        using var writer = BufferFactory.CreateContiguousBufferWriter(isSensitive: false);
        _ = Assert.ThrowsAny<ArgumentException>(() => LengthPrefixed.Write(InvalidText, writer));

        Assert.Equal(0, writer.WrittenCount);
    }

    [Fact]
    public void Write_BytesToClassWriter_WritesTheBigEndianLengthThenTheBytes()
    {
        byte[] value = [1, 2, 3];
        using var writer = BufferFactory.CreateContiguousBufferWriter(isSensitive: false);

        var count = LengthPrefixed.Write(value, writer);

        Assert.Equal(7, count);
        var written = writer.WrittenSpan.ToArray();
        Assert.Equal([0, 0, 0, 3, 1, 2, 3], written);
    }

    [Fact]
    public void Write_BytesToRefStructWriter_WritesTheBigEndianLengthThenTheBytes()
    {
        byte[] value = [1, 2, 3];
        Span<byte> buffer = stackalloc byte[7];
        var writer = buffer.GetFixedBufferWriter();

        var count = LengthPrefixed.Write(value, ref writer);

        Assert.Equal(7, count);
        Assert.Equal(7, writer.WrittenCount);
        var written = buffer.ToArray();
        Assert.Equal([0, 0, 0, 3, 1, 2, 3], written);
    }

    [Fact]
    public void Write_EmptyBytes_WritesAZeroLength()
    {
        using var writer = BufferFactory.CreateContiguousBufferWriter(isSensitive: false);

        var count = LengthPrefixed.Write(ReadOnlySpan<byte>.Empty, writer);

        Assert.Equal(4, count);
        var written = writer.WrittenSpan.ToArray();
        Assert.Equal([0, 0, 0, 0], written);
    }

    [Fact]
    public void Write_BytesLongerThan255_WritesEveryByteOfTheLength()
    {
        var value = new byte[300];
        using var writer = BufferFactory.CreateContiguousBufferWriter(isSensitive: false);

        LengthPrefixed.Write(value, writer);

        var prefix = writer.WrittenSpan[..4].ToArray();
        Assert.Equal([0, 0, 1, 44], prefix);
    }

    [Fact]
    public void Write_FixedWriterTooSmall_ThrowsInvalidOperationException()
    {
        var buffer = new byte[6];

        Assert.Throws<InvalidOperationException>(() =>
        {
            var writer = buffer.AsSpan().GetFixedBufferWriter();
            LengthPrefixed.Write("A256GCM", ref writer);
        });
    }

    [Fact]
    public void Write_NullClassWriterForString_ThrowsArgumentNullException()
    {
        var exception = Assert.Throws<ArgumentNullException>(() =>
            LengthPrefixed.Write("value", null!)
        );

        Assert.Equal("writer", exception.ParamName);
    }

    [Fact]
    public void Write_NullClassWriterForBytes_ThrowsArgumentNullException()
    {
        byte[] value = [1];

        var exception = Assert.Throws<ArgumentNullException>(() =>
            LengthPrefixed.Write(value, null!)
        );

        Assert.Equal("writer", exception.ParamName);
    }

    #endregion

    #region AppendData Tests

    [Fact]
    public void AppendData_String_HashesTheFramedBytes()
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        byte[] framed = [0, 0, 0, 6, .. "tenant"u8, 0, 0, 0, 0];
        var expected = SHA256.HashData(framed);

        LengthPrefixed.AppendData(hash, "tenant");
        LengthPrefixed.AppendData(hash, string.Empty);

        var digest = hash.GetHashAndReset();
        Assert.Equal(expected, digest);
    }

    [Fact]
    public void AppendData_Bytes_HashesTheFramedBytes()
    {
        byte[] value = [1, 2, 3];
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        byte[] framed = [0, 0, 0, 3, 1, 2, 3, 0, 0, 0, 0];
        var expected = SHA256.HashData(framed);

        LengthPrefixed.AppendData(hash, value);
        LengthPrefixed.AppendData(hash, ReadOnlySpan<byte>.Empty);

        var digest = hash.GetHashAndReset();
        Assert.Equal(expected, digest);
    }

    [Fact]
    public void AppendData_InvalidString_ThrowsArgumentException()
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);

        _ = Assert.ThrowsAny<ArgumentException>(() => LengthPrefixed.AppendData(hash, InvalidText));
    }

    [Fact]
    public void AppendData_InvalidString_AppendsNothing()
    {
        using var hash = IncrementalHash.CreateHash(HashAlgorithmName.SHA256);
        var expected = SHA256.HashData(ReadOnlySpan<byte>.Empty);
        _ = Assert.ThrowsAny<ArgumentException>(() => LengthPrefixed.AppendData(hash, InvalidText));

        var digest = hash.GetHashAndReset();
        Assert.Equal(expected, digest);
    }

    [Fact]
    public void AppendData_NullHashForString_ThrowsArgumentNullException()
    {
        var exception = Assert.Throws<ArgumentNullException>(() =>
            LengthPrefixed.AppendData(null!, "value")
        );

        Assert.Equal("hash", exception.ParamName);
    }

    [Fact]
    public void AppendData_NullHashForBytes_ThrowsArgumentNullException()
    {
        byte[] value = [1];

        var exception = Assert.Throws<ArgumentNullException>(() =>
            LengthPrefixed.AppendData(null!, value)
        );

        Assert.Equal("hash", exception.ParamName);
    }

    #endregion
}
