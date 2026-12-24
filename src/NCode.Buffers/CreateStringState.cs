// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

namespace NCode.Buffers;

/// <summary>
/// The caller's state and action, which <see cref="BufferFactory.CreateString{TState}"/> passes to
/// <see cref="string.Create{TState}(int, TState, System.Buffers.SpanAction{char, TState})"/> as one value.
/// </summary>
/// <typeparam name="TState">The type of the caller's state.</typeparam>
/// <param name="state">The caller's state.</param>
/// <param name="action">The caller's action.</param>
internal readonly ref struct CreateStringState<TState>(TState state, WriterAction<TState> action)
    where TState : allows ref struct
{
    /// <summary>
    /// Gets the caller's state.
    /// </summary>
    public TState State { get; } = state;

    /// <summary>
    /// Gets the caller's action.
    /// </summary>
    public WriterAction<TState> Action { get; } = action;
}
