// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Buffers;
using System.Diagnostics;
using System.Runtime.CompilerServices;
using System.Security.Cryptography;
using JetBrains.Annotations;

namespace NCode.Buffers;

/// <summary>
/// A high-performance class implementation of <see cref="IBufferWriter{T}"/> that writes to a fixed-size buffer.
/// Unlike growable buffer writers, this implementation cannot resize and will throw if the buffer capacity is exceeded.
/// </summary>
/// <typeparam name="T">The type of elements in the buffer.</typeparam>
/// <remarks>
/// <para>
/// This class is designed for scenarios where the maximum buffer size is known upfront and no heap allocations are desired
/// during write operations.
/// </para>
/// <para>
/// Unlike <see cref="FixedSpanBufferWriter{T}"/>, this class can be stored in fields and passed to async methods
/// because it uses <see cref="Memory{T}"/> instead of <see cref="Span{T}"/>.
/// </para>
/// <para>
/// The buffer writer tracks the current write position via <see cref="WrittenCount"/> and provides
/// <see cref="WrittenMemory"/> and <see cref="WrittenSpan"/> to access only the written portion of the buffer.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// var buffer = new byte[256];
/// var writer = new FixedMemoryBufferWriter&lt;byte&gt;(buffer);
///
/// // Write some data
/// var memory = writer.GetMemory(10);
/// memory.Span[0] = 0x01;
/// memory.Span[1] = 0x02;
/// writer.Advance(2);
///
/// // Access written data
/// ReadOnlyMemory&lt;byte&gt; written = writer.WrittenMemory; // Contains [0x01, 0x02]
/// </code>
/// </example>
/// <seealso href="/guides/fixed-size-buffer/"/>
[PublicAPI]
public class FixedMemoryBufferWriter<T> : IBufferWriter<T>
{
    /// <summary>
    /// Gets the underlying fixed-size buffer.
    /// </summary>
    private Memory<T> Buffer { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="FixedMemoryBufferWriter{T}"/> class with the specified buffer.
    /// </summary>
    /// <param name="buffer">The fixed-size buffer to write to.</param>
    public FixedMemoryBufferWriter(Memory<T> buffer)
    {
        Buffer = buffer;
    }

    /// <summary>
    /// Gets the total capacity of the underlying buffer.
    /// </summary>
    /// <value>The total number of elements that the buffer can hold.</value>
    public int Capacity => Buffer.Length;

    /// <summary>
    /// Gets the number of elements that have been written to the buffer.
    /// </summary>
    /// <value>The count of elements written so far.</value>
    public int WrittenCount { get; private set; }

    /// <summary>
    /// Gets the amount of free space remaining in the buffer.
    /// </summary>
    /// <value>The number of elements that can still be written before the buffer is full.</value>
    public int FreeCapacity => Buffer.Length - WrittenCount;

    /// <summary>
    /// Gets a <see cref="ReadOnlyMemory{T}"/> of the data that has been written to the buffer.
    /// </summary>
    /// <value>A read-only memory containing all written elements.</value>
    /// <remarks>
    /// The returned memory represents only the portion of the buffer that has been written to,
    /// from index 0 to <see cref="WrittenCount"/> - 1. This memory can be passed to async methods
    /// or stored for later use.
    /// </remarks>
    public ReadOnlyMemory<T> WrittenMemory
    {
        get
        {
            Debug.Assert(WrittenCount >= 0);
            return Buffer[..WrittenCount];
        }
    }

    /// <summary>
    /// Gets a <see cref="ReadOnlySpan{T}"/> of the data that has been written to the buffer.
    /// </summary>
    /// <value>A read-only span containing all written elements.</value>
    /// <remarks>
    /// The returned span represents only the portion of the buffer that has been written to,
    /// from index 0 to <see cref="WrittenCount"/> - 1.
    /// </remarks>
    public ReadOnlySpan<T> WrittenSpan
    {
        get
        {
            Debug.Assert(WrittenCount >= 0);
            return Buffer.Span[..WrittenCount];
        }
    }

    /// <summary>
    /// Clears the written data by resetting the write position to zero.
    /// </summary>
    /// <remarks>
    /// This method does not change the underlying buffer: the elements written so far stay in it, and a later
    /// <see cref="Reset"/> does not reach them, because it zeroes only the elements written since the last call to
    /// <see cref="Clear"/> or <see cref="Reset"/>. To remove a secret, call <see cref="Reset"/> instead of this method,
    /// or zero the whole buffer you gave the writer.
    /// </remarks>
    public void Clear()
    {
        Debug.Assert(WrittenCount >= 0);
        WrittenCount = 0;
    }

    /// <summary>
    /// Resets the buffer writer by zeroing the written part of the buffer and setting the write position to zero.
    /// </summary>
    /// <remarks>
    /// Use this method when the buffer may contain sensitive data that should be securely cleared.
    /// The written elements are zeroed with <see cref="CryptographicOperations.ZeroMemory(Span{byte})"/>,
    /// which the compiler and runtime do not optimize away. When <typeparamref name="T"/> is or contains a
    /// reference, they are set to their default with <see cref="Span{T}.Clear"/>. Elements past the written
    /// part are not touched.
    /// </remarks>
    public void Reset()
    {
        Debug.Assert(WrittenCount >= 0);
        CryptographicOperationsExtensions.ZeroMemoryOrClear(Buffer.Span[..WrittenCount]);
        WrittenCount = 0;
    }

    /// <summary>
    /// Advances the write position by the specified count.
    /// </summary>
    /// <param name="count">The number of elements that have been written to the buffer.</param>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="count"/> is negative.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// <paramref name="count"/> is greater than <see cref="FreeCapacity"/>. The writer is left as it was.
    /// </exception>
    /// <remarks>
    /// Call this method after writing data to the memory/span returned by <see cref="GetMemory"/> or <see cref="GetSpan"/>
    /// to update the write position. The <paramref name="count"/> should be the exact number of elements written.
    /// </remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public void Advance(int count)
    {
        Debug.Assert(WrittenCount >= 0);

        if (count < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(count),
                count,
                "Count cannot be negative."
            );
        }

        if (count > Buffer.Length - WrittenCount)
        {
            throw new InvalidOperationException(
                $"Cannot advance past the end of the buffer. Current position: {WrittenCount}, Capacity: {Buffer.Length}, Requested advance: {count}."
            );
        }

        WrittenCount += count;
    }

    /// <summary>
    /// Returns a <see cref="Memory{T}"/> to write to that is at least the requested size.
    /// </summary>
    /// <param name="sizeHint">The minimum length of the returned <see cref="Memory{T}"/>. If 0, a non-empty buffer is returned if space is available.</param>
    /// <returns>A <see cref="Memory{T}"/> representing the available space for writing.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="sizeHint"/> is negative.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The requested size exceeds the available free capacity. This buffer cannot grow.
    /// </exception>
    /// <remarks>
    /// <para>
    /// After writing to the returned memory, you must call <see cref="Advance"/> to update the write position.
    /// </para>
    /// <para>
    /// The returned memory may be larger than <paramref name="sizeHint"/>; it represents all remaining free space in the buffer.
    /// This memory can be passed to async methods or stored for later use.
    /// </para>
    /// </remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Memory<T> GetMemory(int sizeHint = 0)
    {
        Debug.Assert(WrittenCount >= 0);

        if (sizeHint < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(sizeHint),
                sizeHint,
                "Size hint cannot be negative."
            );
        }

        var freeCapacity = Buffer.Length - WrittenCount;

        if (sizeHint > freeCapacity)
        {
            throw new InvalidOperationException(
                $"The requested size ({sizeHint}) exceeds the available free capacity ({freeCapacity}). This buffer cannot grow."
            );
        }

        return Buffer[WrittenCount..];
    }

    /// <summary>
    /// Returns a <see cref="Span{T}"/> to write to that is at least the requested size.
    /// </summary>
    /// <param name="sizeHint">The minimum length of the returned <see cref="Span{T}"/>. If 0, a non-empty buffer is returned if space is available.</param>
    /// <returns>A <see cref="Span{T}"/> representing the available space for writing.</returns>
    /// <exception cref="ArgumentOutOfRangeException">
    /// <paramref name="sizeHint"/> is negative.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// The requested size exceeds the available free capacity. This buffer cannot grow.
    /// </exception>
    /// <remarks>
    /// <para>
    /// After writing to the returned span, you must call <see cref="Advance"/> to update the write position.
    /// </para>
    /// <para>
    /// The returned span may be larger than <paramref name="sizeHint"/>; it represents all remaining free space in the buffer.
    /// </para>
    /// </remarks>
    [MethodImpl(MethodImplOptions.AggressiveInlining)]
    public Span<T> GetSpan(int sizeHint = 0)
    {
        Debug.Assert(WrittenCount >= 0);

        if (sizeHint < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(sizeHint),
                sizeHint,
                "Size hint cannot be negative."
            );
        }

        var freeCapacity = Buffer.Length - WrittenCount;

        if (sizeHint > freeCapacity)
        {
            throw new InvalidOperationException(
                $"The requested size ({sizeHint}) exceeds the available free capacity ({freeCapacity}). This buffer cannot grow."
            );
        }

        return Buffer.Span[WrittenCount..];
    }
}
