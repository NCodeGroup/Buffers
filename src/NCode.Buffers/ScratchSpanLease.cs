// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Buffers;
using System.Security.Cryptography;
using JetBrains.Annotations;

namespace NCode.Buffers;

/// <summary>
/// A scratch span from <see cref="BufferFactory.RentOrStack{T}(Span{T}, int, bool, out Span{T})"/>: a slice of the
/// caller's stack buffer when the length fits it, and a pooled rental otherwise.
/// </summary>
/// <typeparam name="T">The type of elements in the span. Must be an unmanaged value type.</typeparam>
/// <remarks>
/// <para>
/// Dispose the lease when you are done with the span. When the lease is sensitive, <see cref="Dispose"/> zeroes the
/// span, whether it is on the stack or rented, then returns a rental to its pool.
/// </para>
/// <para>
/// Since this is a ref struct, it can only be used on the stack and cannot be boxed or stored in fields of reference
/// types. A copy of the lease shares its span and its rental, so dispose only one of them.
/// </para>
/// </remarks>
/// <example>
/// <code>
/// var length = 48;
/// using var lease = BufferFactory.RentOrStack(
///     stackalloc byte[64],
///     length,
///     isSensitive: true,
///     out Span&lt;byte&gt; scratch
/// );
/// // scratch is 48 bytes of the stack buffer, and is zeroed when lease is disposed
/// </code>
/// </example>
/// <seealso href="/start/which-buffer/"/>
[PublicAPI]
public readonly ref struct ScratchSpanLease<T> : IDisposable
    where T : unmanaged
{
    /// <summary>
    /// The rental that holds the span, or <see langword="null"/> when the span is on the stack.
    /// </summary>
    private IMemoryOwner<T>? Owner { get; }

    /// <summary>
    /// Whether <see cref="Dispose"/> zeroes the span.
    /// </summary>
    private bool IsSensitive { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="ScratchSpanLease{T}"/> struct.
    /// </summary>
    /// <param name="owner">The rental that holds the span, or <see langword="null"/> when the span is on the stack.</param>
    /// <param name="span">The span the lease hands out.</param>
    /// <param name="isSensitive">Whether <see cref="Dispose"/> zeroes the span.</param>
    internal ScratchSpanLease(IMemoryOwner<T>? owner, Span<T> span, bool isSensitive)
    {
        Owner = owner;
        IsSensitive = isSensitive;
        Span = span;
    }

    /// <summary>
    /// Gets the scratch span, of exactly the length the lease was created for.
    /// </summary>
    /// <remarks>
    /// After <see cref="Dispose"/>, a span on the stack still reads and writes the caller's buffer, and a rented span
    /// belongs to the pool, so stop using the span when you dispose the lease.
    /// </remarks>
    public Span<T> Span { get; }

    /// <summary>
    /// Gets a value indicating whether the span is a pooled rental rather than a slice of the stack buffer.
    /// </summary>
    public bool IsRented => Owner is not null;

    /// <summary>
    /// Zeroes the span when the lease is sensitive, then returns a rental to its pool.
    /// </summary>
    /// <remarks>
    /// The span is zeroed with <see cref="CryptographicOperations.ZeroMemory(Span{byte})"/>. Disposing a default
    /// lease does nothing.
    /// </remarks>
    public void Dispose()
    {
        if (IsSensitive)
        {
            CryptographicOperations.ZeroMemory(Span);
        }

        Owner?.Dispose();
    }
}
