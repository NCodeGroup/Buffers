// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

namespace NCode.Buffers;

/// <summary>
/// Writes to a <see cref="FixedSpanBufferWriter{T}"/> of characters, using a state value.
/// </summary>
/// <typeparam name="TState">
/// The type of the state passed to the action, which may be a ref struct such as a
/// <see cref="ReadOnlySpan{T}"/>.
/// </typeparam>
/// <param name="writer">
/// The writer to write to, passed by reference so the caller sees how far it was advanced.
/// </param>
/// <param name="state">The state the caller passed on.</param>
/// <remarks>
/// <see cref="BufferFactory.CreateString{TState}(int, TState, WriterAction{TState})"/> calls it with a writer over
/// the new string's characters.
/// </remarks>
/// <example>
/// <code>
/// WriterAction&lt;int&gt; writeDigits = static (ref FixedSpanBufferWriter&lt;char&gt; writer, int value) =&gt;
/// {
///     value.TryFormat(writer.GetSpan(), out var written);
///     writer.Advance(written);
/// };
/// var text = BufferFactory.CreateString(3, 123, writeDigits);
/// </code>
/// </example>
/// <seealso href="/guides/secret-of-unknown-length/"/>
public delegate void WriterAction<TState>(ref FixedSpanBufferWriter<char> writer, TState state)
    where TState : allows ref struct;
