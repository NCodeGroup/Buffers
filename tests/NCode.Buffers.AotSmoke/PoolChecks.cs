// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Diagnostics.Metrics;

namespace NCode.Buffers.AotSmoke;

/// <summary>
/// Checks the secure pool, its metrics and its trim after a garbage collection.
/// </summary>
internal static class PoolChecks
{
    private const string RentalsName = "ncode.buffers.secure_pool.rentals";
    private const string TrimmedName = "ncode.buffers.secure_pool.trimmed";

    public static (string Name, Action Run)[] All =>
        [
            ("The secure pool reuses a returned buffer", PoolReusesBuffer),
            ("A scratch span comes from the stack or the pool", ScratchSpanFromStackOrPool),
            ("The secure pool reports each rental through its static meter", PoolReportsRentals),
            (
                "The secure pool drops its cache after a collection when memory pressure is high",
                PoolTrimsAfterCollection
            ),
        ];

    private static void PoolReusesBuffer()
    {
        using var pool = new SecureMemoryPool<byte>();

        var first = pool.Rent(16);
        var firstMemory = first.Memory;
        first.Dispose();

        using var second = pool.Rent(16);

        var isSameBuffer = second.Memory.Equals(firstMemory);

        Check.Expect(isSameBuffer, "the pool did not hand out the returned buffer");
    }

    private static void PoolReportsRentals()
    {
        var rentals = 0L;
        using var listener = Listen(RentalsName, measurement =>
            Interlocked.Add(ref rentals, measurement)
        );

        using (BufferFactory.Rent(16, isSensitive: true, out Span<byte> _)) { }

        var reported = Interlocked.Read(ref rentals);

        Check.Expect(reported >= 1, "the meter reported no rental");
    }

    private static void ScratchSpanFromStackOrPool()
    {
        Span<byte> stackBuffer = stackalloc byte[16];
        stackBuffer.Fill(0xA5);

        using (
            var small = BufferFactory.RentOrStack(
                stackBuffer,
                8,
                isSensitive: true,
                out Span<byte> _
            )
        )
        {
            Check.Expect(!small.IsRented, "a length that fits the stack buffer was rented");
        }

        using var large = BufferFactory.RentOrStack(
            stackBuffer,
            32,
            isSensitive: true,
            out Span<byte> span
        );

        var isZeroed = !stackBuffer[..8].ContainsAnyExcept((byte)0);

        Check.Expect(isZeroed, "the lease did not zero the stack span");
        Check.Expect(large.IsRented, "a length larger than the stack buffer was not rented");
        Check.Expect(span.Length == 32, "the rented span is not the requested length");
    }

    private static void PoolTrimsAfterCollection()
    {
        var trimmed = 0L;
        using var listener = Listen(TrimmedName, measurement =>
            Interlocked.Add(ref trimmed, measurement)
        );
        using var pool = new SecureMemoryPool<byte> { HighPressureThreshold = 0 };

        pool.Rent(16).Dispose();
        GC.Collect();
        GC.WaitForPendingFinalizers();

        var dropped = Interlocked.Read(ref trimmed);

        Check.Expect(dropped >= 1, "the pool did not drop its cached buffer");
    }

    private static MeterListener Listen(string instrumentName, Action<long> onMeasurement)
    {
        var listener = new MeterListener();
        listener.InstrumentPublished = (instrument, subscriber) =>
        {
            if (
                instrument.Meter.Name == BufferMetrics.MeterName
                && instrument.Name == instrumentName
            )
                subscriber.EnableMeasurementEvents(instrument);
        };
        listener.SetMeasurementEventCallback<long>(
            (_, measurement, _, _) => onMeasurement(measurement)
        );
        listener.Start();
        return listener;
    }
}
