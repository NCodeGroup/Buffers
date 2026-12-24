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
            ("A string is written in place through a fixed writer", StringIsWrittenInPlace),
            ("A ref struct writer takes a span copy and a growing write", RefStructWriterGrows),
        ];

    private static void PooledWriterCollectsSegments()
    {
        byte[] chunk = [.. Enumerable.Repeat((byte)0x5A, 3000)];
        using var writer = BufferFactory.CreatePooledBufferWriter(isSensitive: true);

        for (var index = 0; index < 3; index++)
            writer.Write(chunk);

        using var lease = writer.AsReadOnlySequence.GetSpanLease(isSensitive: true);

        var isUniform = !lease.Span.ContainsAnyExcept((byte)0x5A);

        Check.Expect(lease.Span.Length == 9000, "the writer did not collect every byte");
        Check.Expect(isUniform, "the writer collected a wrong byte");
    }

    private static void ContiguousWriterGrows()
    {
        byte[] chunk = [.. Enumerable.Repeat((byte)7, 1000)];
        using var writer = BufferFactory.CreateContiguousBufferWriter(isSensitive: true);

        for (var index = 0; index < 5; index++)
            writer.Write(chunk);

        var isUniform = !writer.WrittenSpan.ContainsAnyExcept((byte)7);

        Check.Expect(writer.WrittenCount == 5000, "the writer did not keep every byte");
        Check.Expect(isUniform, "the writer kept a wrong byte");
    }

    private static void PooledStreamHoldsWrites()
    {
        using var stream = BufferFactory.CreatePooledStream(isSensitive: true);

        stream.Write("secret"u8);

        var holdsWrite = stream.WrittenSpan.SequenceEqual("secret"u8);

        Check.Expect(holdsWrite, "the stream does not hold what was written");
    }

    private static void FixedWritersFill()
    {
        Span<byte> storage = stackalloc byte[4];
        var spanWriter = new FixedSpanBufferWriter<byte>(storage);
        var spanDestination = spanWriter.GetSpan(4);
        "abcd"u8.CopyTo(spanDestination);
        spanWriter.Advance(4);

        var spanHoldsWrite = spanWriter.WrittenSpan.SequenceEqual("abcd"u8);

        Check.Expect(spanHoldsWrite, "the span writer does not hold what was written");

        var memoryWriter = new FixedMemoryBufferWriter<byte>(new byte[4]);
        var memoryDestination = memoryWriter.GetSpan(4);
        "abcd"u8.CopyTo(memoryDestination);
        memoryWriter.Advance(4);

        var memoryHoldsWrite = memoryWriter.WrittenSpan.SequenceEqual("abcd"u8);

        Check.Expect(memoryHoldsWrite, "the memory writer does not hold what was written");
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

        var text = builder.ToString();

        Check.Expect(text == "pin 42!", "the builder does not hold what was appended");
    }

    private static void StringIsWrittenInPlace()
    {
        ReadOnlySpan<byte> digest = [0xDE, 0xAD, 0xBE, 0xEF];

        var text = BufferFactory.CreateString(
            8,
            digest,
            static (ref FixedSpanBufferWriter<char> writer, ReadOnlySpan<byte> bytes) =>
                BinaryTextEncoding.WriteEncoded(bytes, BinaryTextFormat.HexLower, ref writer)
        );

        Check.Expect(text == "deadbeef", "the string does not hold what the action wrote");
        byte[] shortDigest = [0xDE, 0xAD];
        Check.Throws<InvalidOperationException>(
            () => BufferFactory.CreateString(5, shortDigest, WriteHex),
            "a short write made a string"
        );
    }

    private static void WriteHex(ref FixedSpanBufferWriter<char> writer, byte[] bytes) =>
        BinaryTextEncoding.WriteEncoded(bytes, BinaryTextFormat.HexLower, ref writer);

    private static void RefStructWriterGrows()
    {
        Span<byte> storage = stackalloc byte[64];
        var writer = storage.GetFixedBufferWriter();

        BufferWriter.Write(ref writer, "key:"u8);
        var exported = BufferWriter.WriteWithGrowth(
            ref writer,
            40,
            static (int needed, Span<byte> destination, out int written) =>
            {
                written = needed <= destination.Length ? needed : 0;
                return needed <= destination.Length;
            },
            initialSizeHint: 8
        );

        var holdsPrefix = writer.WrittenSpan[..4].SequenceEqual("key:"u8);

        Check.Expect(exported == 40, "the growing write did not write the whole output");
        Check.Expect(writer.WrittenCount == 44, "the writer was not advanced by both writes");
        Check.Expect(holdsPrefix, "the span copy was not kept");
    }
}
