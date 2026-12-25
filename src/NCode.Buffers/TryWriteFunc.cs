// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

namespace NCode.Buffers;

/// <summary>
/// Tries to write to a destination span, using a state value, in the shape of the <c>TryExport…</c> and
/// <c>TryFormat</c> methods.
/// </summary>
/// <typeparam name="TState">
/// The type of the state passed to the function, which may be a ref struct such as a <see cref="ReadOnlySpan{T}"/>.
/// </typeparam>
/// <param name="state">The state the caller passed on.</param>
/// <param name="destination">The span to write to.</param>
/// <param name="written">When the function returns, the number of bytes it wrote to <paramref name="destination"/>.</param>
/// <returns>
/// <see langword="true"/> when the output fit in <paramref name="destination"/>; <see langword="false"/> when the
/// destination was too small.
/// </returns>
/// <remarks>
/// <see cref="BufferWriter.WriteWithGrowth{TState}(System.Buffers.IBufferWriter{byte}, TState, TryWriteFunc{TState}, int)"/>
/// calls it with a larger destination each time it returns <see langword="false"/>.
/// </remarks>
/// <example>
/// <code>
/// TryWriteFunc&lt;int&gt; tryFormat = static (int value, Span&lt;byte&gt; destination, out int written) =&gt;
///     value.TryFormat(destination, out written);
/// </code>
/// </example>
/// <seealso href="/guides/secret-of-unknown-length/"/>
public delegate bool TryWriteFunc<TState>(TState state, Span<byte> destination, out int written)
    where TState : allows ref struct;
