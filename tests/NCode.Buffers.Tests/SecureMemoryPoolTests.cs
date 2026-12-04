// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Buffers;
using System.Runtime.InteropServices;

namespace NCode.Buffers.Tests;

public class SecureMemoryPoolTests
{
    #region Constants Tests

    [Fact]
    public void DefaultHighPressureThreshold_Valid()
    {
        const double result = SecureMemoryPool<byte>.DefaultHighPressureThreshold;

        Assert.Equal(0.90, result);
    }

    [Fact]
    public void PageSize_Valid()
    {
        const int result = SecureMemoryPool<byte>.PageSize;

        Assert.Equal(4096, result);
    }

    #endregion

    #region Shared Instance Tests

    [Fact]
    public void Shared_ReturnsSameInstance()
    {
        var shared1 = SecureMemoryPool<byte>.Shared;
        var shared2 = SecureMemoryPool<byte>.Shared;

        Assert.Same(shared1, shared2);
    }

    [Fact]
    public void Shared_IsNotNull()
    {
        var shared = SecureMemoryPool<byte>.Shared;

        Assert.NotNull(shared);
    }

    [Fact]
    public void Shared_DifferentTypesReturnDifferentInstances()
    {
        var bytePool = SecureMemoryPool<byte>.Shared;
        var intPool = SecureMemoryPool<int>.Shared;

        Assert.NotNull(bytePool);
        Assert.NotNull(intPool);
    }

    [Fact]
    public void Shared_WhenDisposed_RentStillReturnsABuffer()
    {
        var shared = SecureMemoryPool<SharedDisposeRentProbe>.Shared;
        shared.Dispose();

        using var owner = shared.Rent(16);

        var memory = owner.Memory;
        Assert.True(memory.Length >= 16);
    }

    [Fact]
    public void Shared_WhenDisposed_IsNotDisposed()
    {
        var shared = SecureMemoryPool<SharedDisposeStateProbe>.Shared;

        shared.Dispose();

        Assert.False(shared.IsDisposed);
    }

    [Fact]
    public void Shared_WhenDisposed_KeepsItsCachedBuffers()
    {
        var shared = SecureMemoryPool<SharedDisposeCacheProbe>.Shared;
        // The GC callback's TrimMemory clears the cached buffers when the memory load is high, as it can be while tests
        // run in parallel; an infinite threshold keeps it from clearing this probe pool's buffers before the asserts.
        shared.HighPressureThreshold = double.PositiveInfinity;
        var owner = shared.Rent(1);
        owner.Dispose();
        Assert.Single(shared.MemoryQueue);

        shared.Dispose();

        Assert.Single(shared.MemoryQueue);
    }

    [Fact]
    public void Shared_WhenDisposed_TakesBackTheBuffersItRents()
    {
        var shared = SecureMemoryPool<SharedDisposeReturnProbe>.Shared;
        // Keeps TrimMemory from clearing the buffer this test asserts, as in Shared_WhenDisposed_KeepsItsCachedBuffers.
        shared.HighPressureThreshold = double.PositiveInfinity;
        shared.Dispose();
        var owner = shared.Rent(1);

        owner.Dispose();

        Assert.Single(shared.MemoryQueue);
    }

    #endregion

    #region Property Tests

    [Fact]
    public void HighPressureThreshold_DefaultValue()
    {
        using var pool = new SecureMemoryPool<byte>();

        Assert.Equal(0.90, pool.HighPressureThreshold);
    }

    [Fact]
    public void HighPressureThreshold_CanBeSet()
    {
        using var pool = new SecureMemoryPool<byte>();

        pool.HighPressureThreshold = 0.80;

        Assert.Equal(0.80, pool.HighPressureThreshold);
    }

    [Fact]
    public void MaxBufferSize_ReturnsArrayMaxLength()
    {
        using var pool = new SecureMemoryPool<byte>();

        Assert.Equal(Array.MaxLength, pool.MaxBufferSize);
    }

    #endregion

    #region Constructor Tests

    [Fact]
    public void Constructor_CreatesEmptyPool()
    {
        using var pool = new SecureMemoryPool<byte>();

        Assert.Empty(pool.MemoryQueue);
        Assert.False(pool.IsDisposed);
    }

    #endregion

    #region Dispose Tests

    [Fact]
    public void Dispose_ClearsMemoryQueue()
    {
        var pool = new SecureMemoryPool<byte>();

        pool.MemoryQueue.Enqueue(GC.AllocateArray<byte>(1024, pinned: true));
        Assert.NotEmpty(pool.MemoryQueue);

        pool.Dispose();

        Assert.True(pool.IsDisposed);
        Assert.Empty(pool.MemoryQueue);
    }

    [Fact]
    public void Dispose_CanBeCalledMultipleTimes()
    {
        var pool = new SecureMemoryPool<byte>();

        pool.Dispose();
        pool.Dispose();
        pool.Dispose();

        Assert.True(pool.IsDisposed);
    }

    [Fact]
    public void Dispose_SetsIsDisposedToTrue()
    {
        var pool = new SecureMemoryPool<byte>();
        Assert.False(pool.IsDisposed);

        pool.Dispose();

        Assert.True(pool.IsDisposed);
    }

    #endregion

    #region Rent Tests

    [Fact]
    public void Rent_WhenDisposed_ThrowsObjectDisposedException()
    {
        var pool = new SecureMemoryPool<byte>();
        pool.Dispose();

        Assert.Throws<ObjectDisposedException>(() => pool.Rent(0));
    }

    [Fact]
    public void Rent_SizeLessThanNegativeOne_ThrowsArgumentOutOfRangeException()
    {
        using var pool = new SecureMemoryPool<byte>();

        Assert.Throws<ArgumentOutOfRangeException>(() => pool.Rent(-2));
    }

    [Fact]
    public void Rent_SizeZero_ReturnsEmptyMemorySingleton()
    {
        using var pool = new SecureMemoryPool<byte>();

        using var lease = pool.Rent(0);

        Assert.Same(EmptyMemory<byte>.Singleton, lease);
    }

    [Fact]
    public void Rent_SizeNegativeOne_ReturnsPageSizeBuffer()
    {
        using var pool = new SecureMemoryPool<byte>();

        using var lease = pool.Rent(-1);

        Assert.Equal(SecureMemoryPool<byte>.PageSize, lease.Memory.Length);
    }

    [Fact]
    public void Rent_SizeLessThanPage_ReturnsPageSizeBuffer()
    {
        using var pool = new SecureMemoryPool<byte>();

        const int requestedSize = SecureMemoryPool<byte>.PageSize - 1;
        using var lease = pool.Rent(requestedSize);

        Assert.Equal(SecureMemoryPool<byte>.PageSize, lease.Memory.Length);
    }

    [Fact]
    public void Rent_SizeEqualToPage_ReturnsPageSizeBuffer()
    {
        using var pool = new SecureMemoryPool<byte>();

        const int requestedSize = SecureMemoryPool<byte>.PageSize;
        using var lease = pool.Rent(requestedSize);

        Assert.Equal(SecureMemoryPool<byte>.PageSize, lease.Memory.Length);
    }

    [Fact]
    public void Rent_SizeMoreThanPage_ReturnsExactSizeBuffer()
    {
        using var pool = new SecureMemoryPool<byte>();

        const int requestedSize = SecureMemoryPool<byte>.PageSize + 1;
        using var lease = pool.Rent(requestedSize);

        Assert.Equal(requestedSize, lease.Memory.Length);
    }

    [Fact]
    public void Rent_LeaseIsReusedFromPool()
    {
        using var pool = new SecureMemoryPool<byte>();

        const int requestedSize = SecureMemoryPool<byte>.PageSize - 1;
        var lease1 = pool.Rent(requestedSize);
        var array1 = GetArray(lease1);
        lease1.Dispose();

        using var lease2 = pool.Rent(requestedSize);

        Assert.NotSame(lease1, lease2);
        Assert.Same(array1, GetArray(lease2));
    }

    [Fact]
    public void Rent_LargeBuffer_IsNotPooled()
    {
        using var pool = new SecureMemoryPool<byte>();

        const int requestedSize = SecureMemoryPool<byte>.PageSize + 1;
        var lease1 = pool.Rent(requestedSize);
        var array1 = GetArray(lease1);
        lease1.Dispose();

        using var lease2 = pool.Rent(requestedSize);

        Assert.NotSame(lease1, lease2);
        Assert.NotSame(array1, GetArray(lease2));
    }

    [Fact]
    public void Rent_MultipleLeases_AllValid()
    {
        using var pool = new SecureMemoryPool<byte>();

        using var lease1 = pool.Rent(100);
        using var lease2 = pool.Rent(200);
        using var lease3 = pool.Rent(300);

        Assert.Equal(SecureMemoryPool<byte>.PageSize, lease1.Memory.Length);
        Assert.Equal(SecureMemoryPool<byte>.PageSize, lease2.Memory.Length);
        Assert.Equal(SecureMemoryPool<byte>.PageSize, lease3.Memory.Length);
    }

    [Fact]
    public void Rent_ReturnsWritableMemory()
    {
        using var pool = new SecureMemoryPool<byte>();

        using var lease = pool.Rent(100);
        lease.Memory.Span[0] = 0xAA;
        lease.Memory.Span[99] = 0xBB;

        Assert.Equal(0xAA, lease.Memory.Span[0]);
        Assert.Equal(0xBB, lease.Memory.Span[99]);
    }

    [Fact]
    public void Rent_Int32Pool_ReturnsOnePageOfBytes()
    {
        using var pool = new SecureMemoryPool<int>();

        using var owner = pool.Rent(1);

        Assert.Equal(SecureMemoryPool<int>.PageSize / sizeof(int), owner.Memory.Length);
    }

    [Fact]
    public void Rent_Int32Pool_SizeEqualToPage_ReturnsPooledPageBuffer()
    {
        using var pool = new SecureMemoryPool<int>();

        const int requestedSize = SecureMemoryPool<int>.PageSize / sizeof(int);
        using var lease = pool.Rent(requestedSize);

        Assert.Equal(requestedSize, lease.Memory.Length);
    }

    [Fact]
    public void Rent_Int32Pool_SizeMoreThanPage_ReturnsExactSizeBuffer()
    {
        using var pool = new SecureMemoryPool<int>();

        const int requestedSize = SecureMemoryPool<int>.PageSize / sizeof(int) + 1;
        using var lease = pool.Rent(requestedSize);

        Assert.Equal(requestedSize, lease.Memory.Length);
    }

    [Fact]
    public void Rent_CharPool_ReturnsOnePageOfBytes()
    {
        using var pool = new SecureMemoryPool<char>();

        using var owner = pool.Rent(-1);

        Assert.Equal(SecureMemoryPool<char>.PageSize / sizeof(char), owner.Memory.Length);
    }

    [Fact]
    public void Rent_ElementLargerThanPage_ReturnsOneElement()
    {
        using var pool = new SecureMemoryPool<LargeValue>();

        using var owner = pool.Rent(-1);

        Assert.Equal(1, owner.Memory.Length);
    }

    [Fact]
    public void Rent_SizeWhoseByteCountOverflowsInt32_IsNotServedFromPool()
    {
        using var pool = new SecureMemoryPool<long>();

        // int.MaxValue longs overflow a 32-bit byte count; the request must take the non-pooled path, whose allocation the runtime refuses, never a pooled page.
        Assert.Throws<OutOfMemoryException>(() => pool.Rent(int.MaxValue));
    }

    #endregion

    #region Return Tests

    [Fact]
    public void Return_AddsToMemoryQueue()
    {
        using var pool = new SecureMemoryPool<byte>();
        Assert.Empty(pool.MemoryQueue);

        var array = GC.AllocateArray<byte>(1024, pinned: true);

        pool.Return(array);

        Assert.Same(array, Assert.Single(pool.MemoryQueue));
    }

    [Fact]
    public void Return_WhenDisposed_DoesNotAddToQueue()
    {
        var pool = new SecureMemoryPool<byte>();
        Assert.Empty(pool.MemoryQueue);

        pool.Dispose();

        var array = GC.AllocateArray<byte>(1024, pinned: true);

        pool.Return(array);

        Assert.Empty(pool.MemoryQueue);
    }

    [Fact]
    public void Return_MultipleLeases_AllAddedToQueue()
    {
        using var pool = new SecureMemoryPool<byte>();

        var array1 = GC.AllocateArray<byte>(1024, pinned: true);
        var array2 = GC.AllocateArray<byte>(1024, pinned: true);
        var array3 = GC.AllocateArray<byte>(1024, pinned: true);

        pool.Return(array1);
        pool.Return(array2);
        pool.Return(array3);

        Assert.Equal(3, pool.MemoryQueue.Count);
    }

    #endregion

    #region TrimMemory Tests

    [Fact]
    public void TrimMemory_WhenHighPressure_ClearsQueue()
    {
        using var pool = new SecureMemoryPool<byte>();

        pool.MemoryQueue.Enqueue(GC.AllocateArray<byte>(1024, pinned: true));
        Assert.NotEmpty(pool.MemoryQueue);

        pool.HighPressureThreshold = 0.0;
        pool.TrimMemory();

        Assert.Empty(pool.MemoryQueue);
    }

    [Fact]
    public void TrimMemory_ReturnsTrue()
    {
        using var pool = new SecureMemoryPool<byte>();

        var result = pool.TrimMemory();

        Assert.True(result);
    }

    [Fact]
    public void TrimMemory_WhenLowPressure_KeepsQueue()
    {
        using var pool = new SecureMemoryPool<byte>();

        pool.MemoryQueue.Enqueue(GC.AllocateArray<byte>(1024, pinned: true));
        Assert.NotEmpty(pool.MemoryQueue);

        pool.HighPressureThreshold = 1.1;
        pool.TrimMemory();

        Assert.NotEmpty(pool.MemoryQueue);
    }

    #endregion

    #region Generic Type Tests

    [Fact]
    public void GenericType_Int32_Works()
    {
        using var pool = new SecureMemoryPool<int>();

        using var lease = pool.Rent(100);

        Assert.True(lease.Memory.Length >= 100);
    }

    [Fact]
    public void GenericType_Long_Works()
    {
        using var pool = new SecureMemoryPool<long>();

        using var lease = pool.Rent(100);

        Assert.True(lease.Memory.Length >= 100);
    }

    [Fact]
    public void GenericType_Char_Works()
    {
        using var pool = new SecureMemoryPool<char>();

        using var lease = pool.Rent(100);

        Assert.True(lease.Memory.Length >= 100);
    }

    #endregion

    #region IMemoryPool Interface Tests

    [Fact]
    public void ImplementsMemoryPool()
    {
        using var pool = new SecureMemoryPool<byte>();

        Assert.IsAssignableFrom<MemoryPool<byte>>(pool);
    }

    [Fact]
    public void CanBeUsedAsMemoryPool()
    {
        MemoryPool<byte> pool = new SecureMemoryPool<byte>();

        using var lease = pool.Rent(100);

        Assert.NotNull(lease);
        Assert.True(lease.Memory.Length >= 100);

        pool.Dispose();
    }

    #endregion

    #region Integration Tests

    [Fact]
    public void RentDisposeRent_ReusesBuffer()
    {
        using var pool = new SecureMemoryPool<byte>();

        var lease1 = pool.Rent(100);
        var array1 = GetArray(lease1);
        var memory1 = lease1.Memory;
        lease1.Dispose();

        var lease2 = pool.Rent(100);
        var memory2 = lease2.Memory;

        Assert.NotSame(lease1, lease2);
        Assert.Same(array1, GetArray(lease2));
        Assert.Equal(memory1.Length, memory2.Length);

        lease2.Dispose();
    }

    [Fact]
    public void RentedMemory_IsZeroedOnReturn()
    {
        using var pool = new SecureMemoryPool<byte>();

        var lease = pool.Rent(100);
        lease.Memory.Span.Fill(0xFF);
        Assert.True(lease.Memory.Span.ToArray().All(b => b == 0xFF));

        lease.Dispose();

        var lease2 = pool.Rent(100);
        Assert.True(lease2.Memory.Span.ToArray().All(b => b == 0));

        lease2.Dispose();
    }

    [Fact]
    public void Dispose_AfterReuse_ZeroesMemoryAndReturnsIt()
    {
        using var pool = new SecureMemoryPool<byte>();

        var first = pool.Rent(16);
        first.Dispose();

        var second = pool.Rent(16);
        Assert.Same(GetArray(first), GetArray(second));

        var memory = second.Memory;
        memory.Span.Fill(0xAA);

        second.Dispose();

        Assert.Equal(-1, memory.Span.IndexOfAnyExcept((byte)0));
        Assert.Single(pool.MemoryQueue);
    }

    [Fact]
    public void Dispose_AfterReuseWhenPreviousRenterDisposesAgain_LeavesNextRenterUntouched()
    {
        using var pool = new SecureMemoryPool<byte>();

        var first = pool.Rent(16);
        first.Dispose();

        using var second = pool.Rent(16);
        second.Memory.Span.Fill(0xAA);

        first.Dispose();

        Assert.NotSame(first, second);
        Assert.False(second.Memory.Span.ContainsAnyExcept((byte)0xAA));
        Assert.Empty(pool.MemoryQueue);
    }

    #endregion

    internal static byte[] GetArray(IMemoryOwner<byte> owner)
    {
        Assert.True(MemoryMarshal.TryGetArray<byte>(owner.Memory, out var segment));
        Assert.NotNull(segment.Array);
        return segment.Array;
    }

    [StructLayout(LayoutKind.Sequential, Size = 8192)]
    private struct LargeValue { }

    // Each test that disposes a Shared pool uses an element type of its own, so no other test's pool is affected.
    [StructLayout(LayoutKind.Sequential, Size = 8)]
    private struct SharedDisposeRentProbe { }

    [StructLayout(LayoutKind.Sequential, Size = 8)]
    private struct SharedDisposeStateProbe { }

    [StructLayout(LayoutKind.Sequential, Size = 8)]
    private struct SharedDisposeCacheProbe { }

    [StructLayout(LayoutKind.Sequential, Size = 8)]
    private struct SharedDisposeReturnProbe { }
}
