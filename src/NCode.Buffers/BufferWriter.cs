// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Buffers;
using System.Security.Cryptography;
using JetBrains.Annotations;

namespace NCode.Buffers;

/// <summary>
/// Writes to any <see cref="IBufferWriter{T}"/>, ref struct writers such as <see cref="FixedSpanBufferWriter{T}"/>
/// included: a span copied in, and the output of a <c>TryExport…</c> style call that is retried with more room until
/// it fits.
/// </summary>
/// <remarks>
/// Each method has a plain overload for a class writer, and a generic overload that takes the writer by
/// <see langword="ref"/>, so a ref struct or mutable struct writer keeps its position. The BCL's
/// <see cref="BuffersExtensions.Write{T}(IBufferWriter{T}, ReadOnlySpan{T})"/> takes only the interface, which a ref
/// struct can't convert to.
/// </remarks>
/// <example>
/// <code>
/// Span&lt;byte&gt; buffer = stackalloc byte[16];
/// var writer = buffer.GetFixedBufferWriter();
/// BufferWriter.Write(ref writer, "header"u8);
/// </code>
/// </example>
/// <seealso href="/guides/grow-a-contiguous-secret/"/>
[PublicAPI]
public static class BufferWriter
{
    /// <summary>
    /// Copies a span into the writer.
    /// </summary>
    /// <typeparam name="T">The type of the elements.</typeparam>
    /// <param name="writer">The writer that receives the elements.</param>
    /// <param name="value">The elements to copy.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="writer"/> is <see langword="null"/>.</exception>
    /// <remarks>
    /// The writer is asked once for a span of <paramref name="value"/>'s length, and advanced once. An empty
    /// <paramref name="value"/> leaves the writer as it was.
    /// </remarks>
    /// <example>
    /// <code>
    /// using var writer = BufferFactory.CreateContiguousBufferWriter(isSensitive: true);
    /// BufferWriter.Write(writer, "header"u8);
    /// </code>
    /// </example>
    public static void Write<T>(IBufferWriter<T> writer, ReadOnlySpan<T> value) =>
        Write(ref writer, value);

    /// <summary>
    /// Copies a span into the writer.
    /// </summary>
    /// <typeparam name="T">The type of the elements.</typeparam>
    /// <typeparam name="TWriter">
    /// The type of the writer, which may be a ref struct such as <see cref="FixedSpanBufferWriter{T}"/>
    /// or a mutable struct.
    /// </typeparam>
    /// <param name="writer">
    /// The writer that receives the elements, passed by reference so a struct writer keeps its position.
    /// </param>
    /// <param name="value">The elements to copy.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="writer"/> is <see langword="null"/>.</exception>
    /// <remarks>
    /// The writer is asked once for a span of <paramref name="value"/>'s length, and advanced once. An empty
    /// <paramref name="value"/> leaves the writer as it was. A writer that can't hand out a span that long, such as
    /// a <see cref="FixedSpanBufferWriter{T}"/> with too little free capacity, throws its own exception before
    /// anything is copied.
    /// </remarks>
    /// <example>
    /// <code>
    /// Span&lt;byte&gt; buffer = stackalloc byte[16];
    /// var writer = buffer.GetFixedBufferWriter();
    /// BufferWriter.Write(ref writer, "header"u8);
    /// </code>
    /// </example>
    public static void Write<T, TWriter>(ref TWriter writer, ReadOnlySpan<T> value)
        where TWriter : IBufferWriter<T>, allows ref struct
    {
        if (writer is null)
        {
            throw new ArgumentNullException(nameof(writer));
        }

        if (value.IsEmpty)
        {
            return;
        }

        var destination = writer.GetSpan(value.Length);
        value.CopyTo(destination);
        writer.Advance(value.Length);
    }

    /// <summary>
    /// Writes the output of a <c>TryExport…</c> style call to the writer, retrying with a destination twice as large
    /// each time the output does not fit.
    /// </summary>
    /// <typeparam name="TState">
    /// The type of the state passed to <paramref name="tryWrite"/>, which may be a ref struct such as a
    /// <see cref="ReadOnlySpan{T}"/>.
    /// </typeparam>
    /// <param name="writer">The writer that receives the output.</param>
    /// <param name="state">The state to pass to <paramref name="tryWrite"/>.</param>
    /// <param name="tryWrite">The call that tries to write the output to the destination it is given.</param>
    /// <param name="initialSizeHint">The size of the first destination to ask the writer for.</param>
    /// <returns>The number of bytes written to <paramref name="writer"/>, which it is advanced by.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="writer"/> or <paramref name="tryWrite"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="initialSizeHint"/> is not positive.
    /// </exception>
    /// <exception cref="OverflowException">
    /// Thrown when the next destination would be larger than <see cref="int.MaxValue"/> bytes, so an output that
    /// never fits fails instead of growing without bound.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// Thrown when <paramref name="tryWrite"/> returns <see langword="true"/> with a count that is negative or larger
    /// than its destination.
    /// </exception>
    /// <remarks>
    /// <para>
    /// The method asks the writer for a span of the size hint and calls <paramref name="tryWrite"/> with all of it.
    /// When the call returns <see langword="false"/>, the method zeroes the span and asks again with twice the larger
    /// of the hint and the span's length. When it returns <see langword="true"/>, the writer is advanced by the count
    /// it wrote. When it throws, or returns a count out of range, the span is zeroed first, and the writer is not
    /// advanced.
    /// </para>
    /// <para>
    /// The writer keeps nothing of an attempt that did not fit. For a secret, pass a writer from
    /// <see cref="BufferFactory"/> created with <c>isSensitive: true</c>, such as
    /// <see cref="BufferFactory.CreateContiguousBufferWriter(bool, int)"/>, which zeroes each buffer it outgrows.
    /// </para>
    /// </remarks>
    /// <example>
    /// <code>
    /// using var rsa = RSA.Create(2048);
    /// using var writer = BufferFactory.CreateContiguousBufferWriter(isSensitive: true);
    /// var count = BufferWriter.WriteWithGrowth(
    ///     writer,
    ///     rsa,
    ///     static (RSA key, Span&lt;byte&gt; destination, out int written) =&gt;
    ///         key.TryExportPkcs8PrivateKey(destination, out written),
    ///     initialSizeHint: 1024
    /// );
    /// </code>
    /// </example>
    public static int WriteWithGrowth<TState>(
        IBufferWriter<byte> writer,
        TState state,
        TryWriteFunc<TState> tryWrite,
        int initialSizeHint
    )
        where TState : allows ref struct =>
        WriteWithGrowth(ref writer, state, tryWrite, initialSizeHint);

    /// <summary>
    /// Writes the output of a <c>TryExport…</c> style call to the writer, retrying with a destination twice as large
    /// each time the output does not fit.
    /// </summary>
    /// <typeparam name="TState">
    /// The type of the state passed to <paramref name="tryWrite"/>, which may be a ref struct such as a
    /// <see cref="ReadOnlySpan{T}"/>.
    /// </typeparam>
    /// <typeparam name="TWriter">
    /// The type of the writer, which may be a ref struct such as <see cref="FixedSpanBufferWriter{T}"/>
    /// or a mutable struct.
    /// </typeparam>
    /// <param name="writer">
    /// The writer that receives the output, passed by reference so a struct writer keeps its position.
    /// </param>
    /// <param name="state">The state to pass to <paramref name="tryWrite"/>.</param>
    /// <param name="tryWrite">The call that tries to write the output to the destination it is given.</param>
    /// <param name="initialSizeHint">The size of the first destination to ask the writer for.</param>
    /// <returns>The number of bytes written to <paramref name="writer"/>, which it is advanced by.</returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="writer"/> or <paramref name="tryWrite"/> is <see langword="null"/>.
    /// </exception>
    /// <exception cref="ArgumentOutOfRangeException">
    /// Thrown when <paramref name="initialSizeHint"/> is not positive.
    /// </exception>
    /// <exception cref="OverflowException">
    /// Thrown when the next destination would be larger than <see cref="int.MaxValue"/> bytes, so an output that
    /// never fits fails instead of growing without bound.
    /// </exception>
    /// <exception cref="InvalidOperationException">
    /// Thrown when <paramref name="tryWrite"/> returns <see langword="true"/> with a count that is negative or larger
    /// than its destination.
    /// </exception>
    /// <remarks>
    /// <para>
    /// The method asks the writer for a span of the size hint and calls <paramref name="tryWrite"/> with all of it.
    /// When the call returns <see langword="false"/>, the method zeroes the span and asks again with twice the larger
    /// of the hint and the span's length. When it returns <see langword="true"/>, the writer is advanced by the count
    /// it wrote. When it throws, or returns a count out of range, the span is zeroed first, and the writer is not
    /// advanced.
    /// </para>
    /// <para>
    /// A writer that can't hand out a span of the hint, such as a <see cref="FixedSpanBufferWriter{T}"/> whose free
    /// capacity is smaller, throws its own exception, so an output too large for a fixed buffer fails there.
    /// </para>
    /// </remarks>
    /// <example>
    /// <code>
    /// using var rsa = RSA.Create(2048);
    /// Span&lt;byte&gt; buffer = stackalloc byte[4096];
    /// var writer = buffer.GetFixedBufferWriter();
    /// var count = BufferWriter.WriteWithGrowth(
    ///     ref writer,
    ///     rsa,
    ///     static (RSA key, Span&lt;byte&gt; destination, out int written) =&gt;
    ///         key.TryExportSubjectPublicKeyInfo(destination, out written),
    ///     initialSizeHint: 256
    /// );
    /// </code>
    /// </example>
    public static int WriteWithGrowth<TState, TWriter>(
        ref TWriter writer,
        TState state,
        TryWriteFunc<TState> tryWrite,
        int initialSizeHint
    )
        where TState : allows ref struct
        where TWriter : IBufferWriter<byte>, allows ref struct
    {
        if (writer is null)
        {
            throw new ArgumentNullException(nameof(writer));
        }

        ArgumentNullException.ThrowIfNull(tryWrite);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(initialSizeHint);

        var sizeHint = initialSizeHint;
        while (true)
        {
            var destination = writer.GetSpan(sizeHint);
            bool fits;
            int written;
            try
            {
                fits = tryWrite(state, destination, out written);
            }
            catch
            {
                CryptographicOperations.ZeroMemory(destination);
                throw;
            }

            if (fits && (uint)written <= (uint)destination.Length)
            {
                writer.Advance(written);
                return written;
            }

            CryptographicOperations.ZeroMemory(destination);
            if (fits)
            {
                throw new InvalidOperationException(
                    $"The call wrote {written} bytes to a destination of {destination.Length} bytes."
                );
            }

            sizeHint = checked(Math.Max(sizeHint, destination.Length) * 2);
        }
    }
}
