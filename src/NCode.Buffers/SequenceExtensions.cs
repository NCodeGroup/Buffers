// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

#pragma warning disable RS0030 // The documentation names MemoryPool<T>.Shared, the pool for non-sensitive buffers (ADR-1003).

using System.Buffers;
using System.Diagnostics;
using JetBrains.Annotations;
using Nerdbank.Streams;

namespace NCode.Buffers;

/// <summary>
/// Provides extension methods for <c>Sequence&lt;T&gt;</c> to enable secure memory operations
/// and efficient conversion to contiguous spans.
/// </summary>
/// <remarks>
/// <para>
/// These extensions are particularly useful when working with <c>Sequence&lt;T&gt;</c> buffers
/// that may span multiple segments, but you need a contiguous <see cref="ReadOnlySpan{T}"/> for
/// operations that don't support segmented data (e.g., cryptographic APIs, P/Invoke calls).
/// </para>
/// <para>
/// The methods support both sensitive and non-sensitive data modes. When <c>isSensitive</c> is <c>true</c>,
/// buffers are rented from <see cref="SecureMemoryPool{T}"/> and securely zeroed upon disposal.
/// </para>
/// </remarks>
/// <seealso href="/guides/pipes-and-streams/"/>
[PublicAPI]
public static class SequenceExtensions
{
    /// <typeparam name="T">The type of elements in the sequence. Must be an unmanaged value type.</typeparam>
    extension<T>(Sequence<T> buffer)
        where T : unmanaged
    {
        /// <summary>
        /// Gets a <see cref="RefSpanLease{T}"/> that provides access to the underlying data as a contiguous <see cref="ReadOnlySpan{T}"/>.
        /// </summary>
        /// <param name="isSensitive">
        /// When <see langword="true"/>, if a buffer must be rented, it will be allocated from <see cref="SecureMemoryPool{T}"/>
        /// and securely zeroed when disposed. When <see langword="false"/>, the buffer is rented from <see cref="MemoryPool{T}.Shared"/>.
        /// </param>
        /// <returns>
        /// A <see cref="RefSpanLease{T}"/> that provides access to the sequence data as a contiguous <see cref="ReadOnlySpan{T}"/>.
        /// The caller must dispose the lease to release the underlying resources.
        /// </returns>
        /// <exception cref="OverflowException">The sequence is longer than <see cref="int.MaxValue"/> elements and must be copied.</exception>
        /// <remarks>
        /// <para>
        /// <strong>Single-segment optimization:</strong> When the sequence consists of a single segment,
        /// the span is returned directly with no owner, meaning no additional memory allocation occurs and disposing the lease leaves the sequence untouched.
        /// The caller retains ownership of the original sequence, which must remain undisposed while using the span.
        /// </para>
        /// <para>
        /// <strong>Multi-segment handling:</strong> When the sequence spans multiple segments, a buffer is rented
        /// and the data is copied into it. The original sequence remains valid and unchanged.
        /// </para>
        /// <para>
        /// This method does <strong>not</strong> dispose or consume the original sequence. Use
        /// <see cref="ConsumeAsContiguousSpan"/> if you want to transfer ownership.
        /// </para>
        /// </remarks>
        /// <example>
        /// <code>
        /// using var writer = BufferFactory.CreatePooledBufferWriter&lt;byte&gt;(isSensitive: true);
        /// // ... write data to writer ...
        ///
        /// using var lease = writer.GetSpanLease(isSensitive: true);
        /// ProcessData(lease.Span);
        /// // Lease is disposed, rented buffer (if any) is securely zeroed
        /// // Original writer is still valid
        /// </code>
        /// </example>
        [PublicAPI]
        public RefSpanLease<T> GetSpanLease(bool isSensitive)
        {
            return buffer.AsReadOnlySequence.GetSpanLease(isSensitive);
        }

        /// <summary>
        /// Consumes the sequence and returns an <see cref="IDisposable"/> owner along with a contiguous <see cref="ReadOnlySpan{T}"/> of the data.
        /// This method transfers ownership of the underlying buffer to the caller and disposes the original sequence.
        /// </summary>
        /// <param name="isSensitive">
        /// When <see langword="true"/>, if a buffer must be rented, it will be allocated from <see cref="SecureMemoryPool{T}"/>
        /// and securely zeroed when disposed. When <see langword="false"/>, the buffer is rented from <see cref="MemoryPool{T}.Shared"/>.
        /// </param>
        /// <param name="span">
        /// When this method returns, contains a <see cref="ReadOnlySpan{T}"/> representing the contiguous data from the sequence.
        /// This span is valid only while the returned owner has not been disposed.
        /// </param>
        /// <returns>
        /// An <see cref="IDisposable"/> that owns the underlying buffer. The caller must dispose this owner to release resources.
        /// <list type="bullet">
        /// <item><description>For single-segment sequences: returns the original <c>Sequence&lt;T&gt;</c> as the owner.</description></item>
        /// <item><description>For multi-segment sequences: returns an <see cref="IMemoryOwner{T}"/> from the memory pool.</description></item>
        /// </list>
        /// </returns>
        /// <remarks>
        /// <para>
        /// <strong>Ownership transfer:</strong> This method assumes lifecycle ownership of the sequence data.
        /// After calling this method, the original <c>Sequence&lt;T&gt;</c> is disposed (for multi-segment cases)
        /// and should no longer be used. The caller becomes responsible for disposing the returned owner.
        /// </para>
        /// <para>
        /// <strong>Single-segment optimization:</strong> When the sequence consists of a single segment,
        /// the span is returned directly and the sequence itself is returned as the owner.
        /// No data copying or additional allocation occurs.
        /// </para>
        /// <para>
        /// <strong>Multi-segment handling:</strong> When the sequence spans multiple segments, a buffer is rented,
        /// the data is copied into it, and the original sequence is disposed immediately.
        /// </para>
        /// </remarks>
        /// <example>
        /// <code>
        /// using var writer = BufferFactory.CreatePooledBufferWriter&lt;byte&gt;(isSensitive: true);
        /// // ... write data to writer ...
        ///
        /// // Transfer ownership - writer is consumed and should not be used after this
        /// using var owner = writer.ConsumeAsContiguousSpan(isSensitive: true, out var span);
        /// ProcessData(span);
        /// // Owner is disposed, all memory is securely zeroed
        /// </code>
        /// </example>
        [PublicAPI]
        public IDisposable ConsumeAsContiguousSpan(bool isSensitive, out ReadOnlySpan<T> span)
        {
            var sequence = buffer.AsReadOnlySequence;
            if (sequence.IsSingleSegment)
            {
                span = sequence.First.Span;
                return buffer;
            }

            Debug.Assert(buffer.Length <= int.MaxValue, "Sequence length exceeds int.MaxValue.");
            var owner = BufferFactory.Rent(
                (int)buffer.Length,
                isSensitive,
                out Span<T> destination
            );
            try
            {
                sequence.CopyTo(destination);
                span = destination;
                return owner;
            }
            finally
            {
                buffer.Dispose();
            }
        }
    }

    /// <typeparam name="T">The type of elements in the sequence. Must be an unmanaged value type.</typeparam>
    extension<T>(ReadOnlySequence<T> sequence)
        where T : unmanaged
    {
        /// <summary>
        /// Gets a <see cref="RefSpanLease{T}"/> that provides access to the underlying data as a contiguous <see cref="ReadOnlySpan{T}"/>.
        /// </summary>
        /// <param name="isSensitive">
        /// When <see langword="true"/>, if a buffer must be rented, it will be allocated from <see cref="SecureMemoryPool{T}"/>
        /// and securely zeroed when disposed. When <see langword="false"/>, the buffer is rented from <see cref="MemoryPool{T}.Shared"/>.
        /// </param>
        /// <returns>
        /// A <see cref="RefSpanLease{T}"/> that provides access to the sequence data as a contiguous <see cref="ReadOnlySpan{T}"/>.
        /// The caller must dispose the lease to release the underlying resources.
        /// </returns>
        /// <exception cref="OverflowException">The sequence is longer than <see cref="int.MaxValue"/> elements and must be copied.</exception>
        /// <remarks>
        /// <para>
        /// <strong>Single-segment optimization:</strong> When the sequence consists of a single segment,
        /// the span is returned directly with no owner, meaning no additional memory allocation occurs and disposing the lease leaves the sequence untouched.
        /// The caller retains ownership of the memory behind the sequence, which must remain valid while using the span.
        /// </para>
        /// <para>
        /// <strong>Multi-segment handling:</strong> When the sequence spans multiple segments, a buffer is rented
        /// and the data is copied into it. The original sequence remains valid and unchanged.
        /// </para>
        /// </remarks>
        /// <example>
        /// <code>
        /// var first = new MemorySegment&lt;byte&gt;(new byte[] { 1, 2, 3 });
        /// var last = first.Append(new byte[] { 4, 5, 6 });
        /// var sequence = new ReadOnlySequence&lt;byte&gt;(first, 0, last, last.Memory.Length);
        ///
        /// using var lease = sequence.GetSpanLease(isSensitive: true);
        /// ProcessData(lease.Span);
        /// // Lease is disposed, rented buffer (if any) is securely zeroed
        /// </code>
        /// </example>
        [PublicAPI]
        public RefSpanLease<T> GetSpanLease(bool isSensitive)
        {
            if (sequence.IsSingleSegment)
            {
                return new RefSpanLease<T>(owner: null, sequence.First.Span);
            }

            var owner = BufferFactory.Rent(
                checked((int)sequence.Length),
                isSensitive,
                out Span<T> destination
            );
            sequence.CopyTo(destination);
            return new RefSpanLease<T>(owner, destination);
        }
    }
}
