// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

namespace NCode.Buffers.AotSmoke;

/// <summary>
/// Fails a smoke check.
/// </summary>
internal static class Check
{
    /// <summary>
    /// Throws when <paramref name="condition"/> is <see langword="false"/>.
    /// </summary>
    public static void Expect(bool condition, string message)
    {
        if (!condition)
            throw new CheckFailedException(message);
    }

    /// <summary>
    /// Throws unless <paramref name="action"/> throws <typeparamref name="TException"/>.
    /// </summary>
    public static void Throws<TException>(Action action, string message)
        where TException : Exception
    {
        try
        {
            action();
        }
        catch (TException)
        {
            return;
        }

        throw new CheckFailedException(message);
    }
}
