// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

namespace NCode.Buffers.AotSmoke;

/// <summary>
/// Checks the secret holders and the zeroing helpers.
/// </summary>
internal static class SecretChecks
{
    public static (string Name, Action Run)[] All =>
        [
            (
                "A rented sensitive buffer is zeroed when its owner is disposed",
                RentedBufferIsZeroed
            ),
            (
                "A secret reveals its value, never prints it and compares in fixed time",
                SecretHoldsItsValue
            ),
            ("A secret built in place holds the value the callback wrote", SecretBuiltInPlace),
            ("A pinned array is zeroed when its lifetime ends", PinnedArrayIsZeroed),
            (
                "Zeroing and fixed-time comparison work on any unmanaged element",
                ZeroingAndComparison
            ),
        ];

    private static void RentedBufferIsZeroed()
    {
        Memory<byte> memory;

        using (BufferFactory.Rent(32, isSensitive: true, out memory))
        {
            memory.Span.Fill(0xAB);
            Check.Expect(memory.Length == 32, "the rented buffer is not the length asked for");
        }

        Check.Expect(
            !memory.Span.ContainsAnyExcept((byte)0),
            "the rented buffer holds bytes after its owner is disposed"
        );
    }

    private static void SecretHoldsItsValue()
    {
        using var secret = Secret.Create<byte>("correct horse"u8);

        Check.Expect(
            secret.Reveal().SequenceEqual("correct horse"u8),
            "the secret does not reveal its value"
        );
        Check.Expect(
            secret.FixedTimeEquals("correct horse"u8),
            "the secret does not equal its own value"
        );
        Check.Expect(
            !secret.FixedTimeEquals("correct horsf"u8),
            "the secret equals a different value"
        );
        Check.Expect(
            !secret.ToString().Contains("correct", StringComparison.Ordinal),
            "ToString prints the value"
        );
    }

    private static void SecretBuiltInPlace()
    {
        using var secret = Secret.Create<byte, byte>(8, 7, static (span, fill) => span.Fill(fill));

        Check.Expect(secret.Length == 8, "the secret is not the length asked for");
        Check.Expect(
            !secret.Reveal().ContainsAnyExcept((byte)7),
            "the secret does not hold what the callback wrote"
        );
    }

    private static void PinnedArrayIsZeroed()
    {
        byte[] array;

        using (var lifetime = BufferFactory.CreatePinnedArray(16))
        {
            array = lifetime.PinnedArray;
            array.AsSpan().Fill(0xCD);
        }

        Check.Expect(
            !array.AsSpan().ContainsAnyExcept((byte)0),
            "the pinned array holds bytes after its lifetime ends"
        );
    }

    private static void ZeroingAndComparison()
    {
        int[] left = [1, 2, 3, 4];
        int[] right = [1, 2, 3, 4];

        Check.Expect(
            CryptographicOperationsExtensions.FixedTimeEquals<int>(left, right),
            "equal spans compare unequal"
        );

        CryptographicOperationsExtensions.ZeroMemory<int>(left);

        Check.Expect(!left.AsSpan().ContainsAnyExcept(0), "ZeroMemory left a nonzero element");
        Check.Expect(
            !CryptographicOperationsExtensions.FixedTimeEquals<int>(left, right),
            "different spans compare equal"
        );
    }
}
