// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Buffers;

namespace NCode.Buffers.Tests;

public class BufferWriterTests
{
    #region Write Tests

    [Fact]
    public void Write_ClassWriter_CopiesTheSpan()
    {
        using var writer = BufferFactory.CreateContiguousBufferWriter(isSensitive: false);

        BufferWriter.Write(writer, "header"u8);
        BufferWriter.Write(writer, "body"u8);

        var matches = writer.WrittenSpan.SequenceEqual("headerbody"u8);
        Assert.True(matches);
    }

    [Fact]
    public void Write_RefStructWriter_CopiesTheSpanAndAdvancesTheCallersWriter()
    {
        Span<byte> buffer = stackalloc byte[16];
        var writer = buffer.GetFixedBufferWriter();

        BufferWriter.Write(ref writer, "header"u8);
        BufferWriter.Write(ref writer, "body"u8);

        Assert.Equal(10, writer.WrittenCount);
        var matches = writer.WrittenSpan.SequenceEqual("headerbody"u8);
        Assert.True(matches);
    }

    [Fact]
    public void Write_CharElements_CopiesTheSpan()
    {
        Span<char> buffer = stackalloc char[8];
        var writer = buffer.GetFixedBufferWriter();
        ReadOnlySpan<char> value = "abc";

        BufferWriter.Write(ref writer, value);

        var text = writer.WrittenSpan.ToString();
        Assert.Equal("abc", text);
    }

    [Fact]
    public void Write_EmptySpan_AsksTheWriterForNoSpan()
    {
        var writer = new RecordingWriter();

        BufferWriter.Write(writer, ReadOnlySpan<byte>.Empty);

        Assert.Empty(writer.Requests);
    }

    [Fact]
    public void Write_EmptySpan_AdvancesTheWriterByNothing()
    {
        var writer = new RecordingWriter();

        BufferWriter.Write(writer, ReadOnlySpan<byte>.Empty);

        Assert.Equal(0, writer.WrittenCount);
    }

    [Fact]
    public void Write_SpanLongerThanFixedWriter_ThrowsInvalidOperationException()
    {
        var buffer = new byte[4];

        Assert.Throws<InvalidOperationException>(() =>
        {
            var writer = buffer.AsSpan().GetFixedBufferWriter();
            BufferWriter.Write(ref writer, "header"u8);
        });
    }

    [Fact]
    public void Write_NullClassWriter_ThrowsArgumentNullException()
    {
        var exception = Assert.Throws<ArgumentNullException>(() =>
            BufferWriter.Write<byte>(null!, "header"u8)
        );

        Assert.Equal("writer", exception.ParamName);
    }

    #endregion

    #region WriteWithGrowth Tests

    [Fact]
    public void WriteWithGrowth_OutputFitsTheFirstDestination_WritesItOnce()
    {
        var writer = new RecordingWriter();

        var count = BufferWriter.WriteWithGrowth(writer, 5, TryWriteZeros, initialSizeHint: 8);

        Assert.Equal(5, count);
        Assert.Equal([8], writer.Requests);
        Assert.Equal(5, writer.WrittenCount);
    }

    [Fact]
    public void WriteWithGrowth_OutputDoesNotFit_RetriesWithTwiceTheSize()
    {
        var writer = new RecordingWriter();

        var count = BufferWriter.WriteWithGrowth(writer, 20, TryWriteZeros, initialSizeHint: 4);

        Assert.Equal(20, count);
        Assert.Equal([4, 8, 16, 32], writer.Requests);
        Assert.Equal(20, writer.WrittenCount);
    }

    [Fact]
    public void WriteWithGrowth_WriterHandsOutMoreThanTheHint_DoublesTheLargerSize()
    {
        var writer = new RecordingWriter(minimumLength: 10);

        BufferWriter.WriteWithGrowth(writer, 30, TryWriteZeros, initialSizeHint: 4);

        Assert.Equal([4, 20, 40], writer.Requests);
    }

    [Fact]
    public void WriteWithGrowth_OutputDoesNotFit_ZeroesEachDestinationItDropped()
    {
        var writer = new RecordingWriter();

        BufferWriter.WriteWithGrowth(writer, 20, TryFillThenWrite, initialSizeHint: 8);

        Action<byte[]> isZeroed = destination =>
        {
            var hasNonZero = destination.AsSpan().ContainsAnyExcept((byte)0);
            Assert.False(hasNonZero);
        };
        Action<byte[]> isNotZeroed = destination =>
        {
            var hasData = destination.AsSpan().ContainsAnyExcept((byte)0);
            Assert.True(hasData);
        };

        Assert.Collection(writer.Destinations, isZeroed, isZeroed, isNotZeroed);
    }

    [Fact]
    public void WriteWithGrowth_ContiguousWriter_GrowsAndKeepsTheOutput()
    {
        using var writer = BufferFactory.CreateContiguousBufferWriter(
            isSensitive: true,
            initialCapacity: 16
        );
        BufferWriter.Write(writer, "prefix"u8);

        var count = BufferWriter.WriteWithGrowth(writer, 1000, TryWriteSevens, initialSizeHint: 16);

        Assert.Equal(1000, count);
        Assert.Equal(1006, writer.WrittenCount);
        var keepsPrefix = writer.WrittenSpan[..6].SequenceEqual("prefix"u8);
        var isOutput = !writer.WrittenSpan[6..].ContainsAnyExcept((byte)7);
        Assert.True(keepsPrefix);
        Assert.True(isOutput);
    }

    [Fact]
    public void WriteWithGrowth_RefStructWriterAndRefStructState_WritesTheOutput()
    {
        Span<byte> buffer = stackalloc byte[64];
        var writer = buffer.GetFixedBufferWriter();
        ReadOnlySpan<byte> value = "exported"u8;

        var count = BufferWriter.WriteWithGrowth(
            ref writer,
            value,
            static (ReadOnlySpan<byte> state, Span<byte> destination, out int written) =>
            {
                written = state.Length;
                return state.TryCopyTo(destination);
            },
            initialSizeHint: 4
        );

        Assert.Equal(8, count);
        Assert.Equal(8, writer.WrittenCount);
        var matches = writer.WrittenSpan.SequenceEqual("exported"u8);
        Assert.True(matches);
    }

    [Fact]
    public void WriteWithGrowth_OutputNeverFits_ThrowsOverflowException()
    {
        var writer = new RecordingWriter(maximumLength: 16);

        Assert.Throws<OverflowException>(() =>
            BufferWriter.WriteWithGrowth(writer, 0, TryNeverFit, initialSizeHint: 1)
        );

        Assert.Equal(0, writer.WrittenCount);
    }

    [Fact]
    public void WriteWithGrowth_CountLargerThanDestination_ThrowsInvalidOperationException()
    {
        var writer = new RecordingWriter();

        var exception = Assert.Throws<InvalidOperationException>(() =>
            BufferWriter.WriteWithGrowth(writer, 9, TryFillAndClaim, initialSizeHint: 8)
        );

        Assert.Equal("The call wrote 9 bytes to a destination of 8 bytes.", exception.Message);
    }

    [Fact]
    public void WriteWithGrowth_CountLargerThanDestination_LeavesTheWriterEmpty()
    {
        var writer = new RecordingWriter();

        _ = Assert.Throws<InvalidOperationException>(() =>
            BufferWriter.WriteWithGrowth(writer, 9, TryFillAndClaim, initialSizeHint: 8)
        );

        Assert.Equal(0, writer.WrittenCount);
    }

    [Fact]
    public void WriteWithGrowth_CountLargerThanDestination_ZeroesTheDestination()
    {
        var writer = new RecordingWriter();

        _ = Assert.Throws<InvalidOperationException>(() =>
            BufferWriter.WriteWithGrowth(writer, 9, TryFillAndClaim, initialSizeHint: 8)
        );

        var isZeroed = !writer.Destinations[0].AsSpan().ContainsAnyExcept((byte)0);
        Assert.True(isZeroed);
    }

    [Fact]
    public void WriteWithGrowth_NegativeCount_ThrowsInvalidOperationException()
    {
        var writer = new RecordingWriter();

        Assert.Throws<InvalidOperationException>(() =>
            BufferWriter.WriteWithGrowth(writer, -1, TryFillAndClaim, initialSizeHint: 8)
        );

        Assert.Equal(0, writer.WrittenCount);
    }

    [Fact]
    public void WriteWithGrowth_TryWriteThrows_Rethrows()
    {
        var writer = new RecordingWriter();

        Assert.Throws<CryptographicTestException>(() =>
            BufferWriter.WriteWithGrowth(writer, 0, TryFillThenThrow, initialSizeHint: 8)
        );
    }

    [Fact]
    public void WriteWithGrowth_TryWriteThrows_LeavesTheWriterEmpty()
    {
        var writer = new RecordingWriter();

        _ = Assert.Throws<CryptographicTestException>(() =>
            BufferWriter.WriteWithGrowth(writer, 0, TryFillThenThrow, initialSizeHint: 8)
        );

        Assert.Equal(0, writer.WrittenCount);
    }

    [Fact]
    public void WriteWithGrowth_TryWriteThrows_ZeroesTheDestination()
    {
        var writer = new RecordingWriter();

        _ = Assert.Throws<CryptographicTestException>(() =>
            BufferWriter.WriteWithGrowth(writer, 0, TryFillThenThrow, initialSizeHint: 8)
        );

        var isZeroed = !writer.Destinations[0].AsSpan().ContainsAnyExcept((byte)0);
        Assert.True(isZeroed);
    }

    [Fact]
    public void WriteWithGrowth_NullClassWriter_ThrowsArgumentNullException()
    {
        var exception = Assert.Throws<ArgumentNullException>(() =>
            BufferWriter.WriteWithGrowth(null!, 1, TryWriteZeros, initialSizeHint: 8)
        );

        Assert.Equal("writer", exception.ParamName);
    }

    [Fact]
    public void WriteWithGrowth_NullTryWrite_ThrowsArgumentNullException()
    {
        var writer = new RecordingWriter();

        var exception = Assert.Throws<ArgumentNullException>(() =>
            BufferWriter.WriteWithGrowth(writer, 1, (TryWriteFunc<int>)null!, initialSizeHint: 8)
        );

        Assert.Equal("tryWrite", exception.ParamName);
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    public void WriteWithGrowth_SizeHintNotPositive_ThrowsArgumentOutOfRangeException(int sizeHint)
    {
        var writer = new RecordingWriter();

        var exception = Assert.Throws<ArgumentOutOfRangeException>(() =>
            BufferWriter.WriteWithGrowth(writer, 1, TryWriteZeros, sizeHint)
        );

        Assert.Equal("initialSizeHint", exception.ParamName);
    }

    #endregion

    // Writes `needed` zero bytes when they fit.
    private static bool TryWriteZeros(int needed, Span<byte> destination, out int written)
    {
        written = needed <= destination.Length ? needed : 0;
        return needed <= destination.Length;
    }

    // Writes `needed` bytes of 7 when they fit.
    private static bool TryWriteSevens(int needed, Span<byte> destination, out int written)
    {
        if (needed > destination.Length)
        {
            written = 0;
            return false;
        }

        destination[..needed].Fill(7);
        written = needed;
        return true;
    }

    // Fills the whole destination with 0xA5, as a partial export would, and fits only when `needed` does.
    private static bool TryFillThenWrite(int needed, Span<byte> destination, out int written)
    {
        destination.Fill(0xA5);
        written = needed <= destination.Length ? needed : 0;
        return needed <= destination.Length;
    }

    // Never fits.
    private static bool TryNeverFit(int needed, Span<byte> destination, out int written)
    {
        written = 0;
        return false;
    }

    // Fills the destination, then claims to have written `claimed` bytes.
    private static bool TryFillAndClaim(int claimed, Span<byte> destination, out int written)
    {
        destination.Fill(0xA5);
        written = claimed;
        return true;
    }

    // Fills the destination, then throws.
    private static bool TryFillThenThrow(int needed, Span<byte> destination, out int written)
    {
        destination.Fill(0xA5);
        throw new CryptographicTestException();
    }

    private sealed class CryptographicTestException : Exception;

    // A writer that hands out a new array for each request, of the hint's length clamped to the given bounds, and
    // records each request and array.
    private sealed class RecordingWriter(int minimumLength = 0, int maximumLength = int.MaxValue)
        : IBufferWriter<byte>
    {
        public List<int> Requests { get; } = [];

        public List<byte[]> Destinations { get; } = [];

        public int WrittenCount { get; private set; }

        public void Advance(int count) => WrittenCount += count;

        public Memory<byte> GetMemory(int sizeHint = 0) => throw new NotSupportedException();

        public Span<byte> GetSpan(int sizeHint = 0)
        {
            Requests.Add(sizeHint);
            var length = Math.Clamp(sizeHint, minimumLength, maximumLength);
            var destination = new byte[length];
            Destinations.Add(destination);
            return destination;
        }
    }
}
