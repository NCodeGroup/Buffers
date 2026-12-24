// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Buffers;

namespace NCode.Buffers.Tests;

public class ScratchSpanLeaseTests
{
    #region IsRented Property Tests

    [Fact]
    public void IsRented_WithOwner_ReturnsTrue()
    {
        var owner = new RecordingOwner(16);
        var lease = new ScratchSpanLease<byte>(owner, owner.Memory.Span, isSensitive: false);

        Assert.True(lease.IsRented);
    }

    [Fact]
    public void IsRented_WithoutOwner_ReturnsFalse()
    {
        Span<byte> buffer = stackalloc byte[16];
        var lease = new ScratchSpanLease<byte>(owner: null, buffer, isSensitive: false);

        Assert.False(lease.IsRented);
    }

    #endregion

    #region Dispose Tests

    [Fact]
    public void Dispose_SensitiveWithOwner_ZeroesTheSpanThenDisposesTheOwner()
    {
        var owner = new RecordingOwner(16);
        owner.Memory.Span.Fill(0xA5);
        var scratch = owner.Memory.Span[..8];
        var lease = new ScratchSpanLease<byte>(owner, scratch, isSensitive: true);

        lease.Dispose();

        Assert.True(owner.IsDisposed);
        var wasZeroedFirst = !owner.SpanAtDispose.ContainsAnyExcept((byte)0);
        Assert.True(wasZeroedFirst);
        var firstNonZero = owner.Memory.Span.IndexOfAnyExcept((byte)0);
        Assert.Equal(8, firstNonZero);
    }

    [Fact]
    public void Dispose_NotSensitiveWithOwner_DisposesTheOwnerAndLeavesTheSpan()
    {
        var owner = new RecordingOwner(16);
        owner.Memory.Span.Fill(0xA5);
        var lease = new ScratchSpanLease<byte>(owner, owner.Memory.Span, isSensitive: false);

        lease.Dispose();

        Assert.True(owner.IsDisposed);
        var isUnchanged = !owner.Memory.Span.ContainsAnyExcept((byte)0xA5);
        Assert.True(isUnchanged);
    }

    [Fact]
    public void Dispose_DefaultLease_DoesNothing()
    {
        var lease = default(ScratchSpanLease<byte>);

        lease.Dispose();

        Assert.True(lease.Span.IsEmpty);
        Assert.False(lease.IsRented);
    }

    #endregion

    private sealed class RecordingOwner(int length) : IMemoryOwner<byte>
    {
        public Memory<byte> Memory { get; } = new byte[length];

        public bool IsDisposed { get; private set; }

        public byte[] SpanAtDispose { get; private set; } = [];

        public void Dispose()
        {
            SpanAtDispose = Memory.Span[..8].ToArray();
            IsDisposed = true;
        }
    }
}
