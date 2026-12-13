// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Buffers;

namespace NCode.Buffers.AotSmoke;

/// <summary>
/// Checks the buffer writers, the stream and the text builder.
/// </summary>
internal static class WriterChecks
{
    public static (string Name, Action Run)[] All =>
        [
            (
                "A pooled buffer writer collects a secret across segments",
                PooledWriterCollectsSegments
            ),
            ("A contiguous buffer writer grows in one piece", ContiguousWriterGrows),
            ("A pooled stream holds what is written to it", PooledStreamHoldsWrites),
            ("The fixed-size writers fill their buffer and refuse more", FixedWritersFill),
            ("A pooled text builder appends text and formatted values", TextBuilderAppends),
        ];

    private static void PooledWriterCollectsSegments()
    {
        byte[] chunk = [.. Enumerable.Repeat((byte)0x5A, 3000)];
        using var writer = BufferFactory.CreatePooledBufferWriter(isSensitive: true);

        for (var index = 0; index < 3; index++)
            writer.Write(chunk);

        using var lease = writer.AsReadOnlySequence.GetSpanLease(isSensitive: true);

        Check.Expect(lease.Span.Length == 9000, "the writer did not collect every byte");
        Check.Expect(
            !lease.Span.ContainsAnyExcept((byte)0x5A),
            "the writer collected a wrong byte"
        );
    }

    private static void ContiguousWriterGrows()
    {
        byte[] chunk = [.. Enumerable.Repeat((byte)7, 1000)];
        using var writer = BufferFactory.CreateContiguousBufferWriter(isSensitive: true);

        for (var index = 0; index < 5; index++)
            writer.Write(chunk);

        Check.Expect(writer.WrittenCount == 5000, "the writer did not keep every byte");
        Check.Expect(
            !writer.WrittenSpan.ContainsAnyExcept((byte)7),
            "the writer kept a wrong byte"
        );
    }

    private static void PooledStreamHoldsWrites()
    {
        using var stream = BufferFactory.CreatePooledStream(isSensitive: true);

        stream.Write("secret"u8);

        Check.Expect(
            stream.WrittenSpan.SequenceEqual("secret"u8),
            "the stream does not hold what was written"
        );
    }

    private static void FixedWritersFill()
    {
        Span<byte> storage = stackalloc byte[4];
        var spanWriter = new FixedSpanBufferWriter<byte>(storage);
        "abcd"u8.CopyTo(spanWriter.GetSpan(4));
        spanWriter.Advance(4);

        Check.Expect(
            spanWriter.WrittenSpan.SequenceEqual("abcd"u8),
            "the span writer does not hold what was written"
        );

        var memoryWriter = new FixedMemoryBufferWriter<byte>(new byte[4]);
        "abcd"u8.CopyTo(memoryWriter.GetSpan(4));
        memoryWriter.Advance(4);

        Check.Expect(
            memoryWriter.WrittenSpan.SequenceEqual("abcd"u8),
            "the memory writer does not hold what was written"
        );
        Check.Throws<InvalidOperationException>(
            () => memoryWriter.GetSpan(1),
            "a full memory writer gave more room"
        );
    }

    private static void TextBuilderAppends()
    {
        using var builder = new PooledTextBuilder(isSensitive: true);

        builder.Append("pin ");
        builder.Append(42);
        builder.Append('!');

        Check.Expect(
            builder.ToString() == "pin 42!",
            "the builder does not hold what was appended"
        );
    }
}
