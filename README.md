<!-- template:readme-header -->
<p align="center">
  <img src="NCodeGroup.png" alt="NCode Group" width="96" height="96">
</p>

<h1 align="center">NCode.Buffers</h1>

<p align="center">
  Pinned, pooled .NET buffers that zero themselves on dispose, for keys and other secrets, plus fixed-size buffer writers and string splitting without substring copies.
</p>

<p align="center">
  <a href="https://www.nuget.org/packages/NCode.Buffers/"><img alt="NuGet version" src="https://img.shields.io/nuget/v/NCode.Buffers?logo=nuget"></a>
  <a href="https://www.nuget.org/packages/NCode.Buffers/"><img alt="NuGet downloads" src="https://img.shields.io/nuget/dt/NCode.Buffers?logo=nuget"></a>
  <a href="https://github.com/NCodeGroup/Buffers/actions/workflows/ci.yml?query=branch%3Amain"><img alt="CI" src="https://github.com/NCodeGroup/Buffers/actions/workflows/ci.yml/badge.svg?branch=main"></a>
  <a href="https://www.nuget.org/packages/NCode.Buffers#supportedframeworks-body-tab"><img alt="Target framework" src="https://img.shields.io/badge/dynamic/xml?url=https%3A%2F%2Fraw.githubusercontent.com%2FNCodeGroup%2FBuffers%2Fmain%2Fsrc%2FNCode.Buffers%2FNCode.Buffers.csproj&query=%2F%2FTargetFramework%20%7C%20%2F%2FTargetFrameworks&label=target&logo=dotnet&color=512BD4"></a>
  <a href="https://buffers.ncode.io/"><img alt="Documentation" src="https://img.shields.io/badge/docs-buffers.ncode.io-512BD4"></a>
  <a href="LICENSE.txt"><img alt="License" src="https://img.shields.io/github/license/NCodeGroup/Buffers"></a>
  <a href="https://scorecard.dev/viewer/?uri=github.com/NCodeGroup/Buffers"><img alt="OpenSSF Scorecard" src="https://api.scorecard.dev/projects/github.com/NCodeGroup/Buffers/badge"></a>
  <a href="https://www.bestpractices.dev/projects/16727"><img alt="OpenSSF Best Practices" src="https://www.bestpractices.dev/projects/16727/badge"></a>
</p>
<!-- /template:readme-header -->

<p align="center">
  <a href="https://codecov.io/gh/NCodeGroup/Buffers"><img alt="Coverage" src="https://codecov.io/gh/NCodeGroup/Buffers/branch/main/graph/badge.svg"></a>
</p>

The [documentation site](https://buffers.ncode.io/) has a quick start, a guide for each task, the concepts behind the buffers, the evidence for each guarantee and a reference for every public member.

Issues and discussion are welcome, and code is by invitation while the design settles, as [CONTRIBUTING.md](CONTRIBUTING.md) says.

## Installation

```shell
dotnet add package NCode.Buffers
```

The target frameworks are the ones the package's `.csproj` declares; they are listed on [nuget.org's Frameworks tab](https://www.nuget.org/packages/NCode.Buffers#supportedframeworks-body-tab) and shown by the badge above. [CHANGELOG.md](CHANGELOG.md) records when a framework is added or dropped and which release line to stay on. The package depends on Nerdbank.Streams, whose `Sequence<T>` the pooled buffer writers return.

The package is trim and native AOT compatible: its assembly is marked trimmable and AOT compatible, the trim and AOT analyzers run on every build, and CI publishes [a smoke application](tests/NCode.Buffers.AotSmoke/Smoke.cs) with `PublishAot` and runs the native binary ([ADR-1037](docs/decisions/1037-the-package-is-trim-and-native-aot-compatible-checked-by-a-published-smoke-application.md)).

## Quick start

This example derives a key from a password, verifies an HMAC-SHA256 signature with it, and zeroes the derived key and the expected MAC when the method returns.

<!-- snippet: QuickStart -->
```cs
using System.Security.Cryptography;
using NCode.Buffers;

public static class Signatures
{
    public static bool VerifySignature(
        ReadOnlySpan<byte> password,
        ReadOnlySpan<byte> salt,
        ReadOnlySpan<byte> payload,
        ReadOnlySpan<byte> signature
    )
    {
        // A pinned, pooled 32-byte key, zeroed when keyOwner is disposed.
        using var keyOwner = BufferFactory.Rent(32, isSensitive: true, out Span<byte> key);
        Rfc2898DeriveBytes.Pbkdf2(
            password,
            salt,
            key,
            iterations: 600_000,
            HashAlgorithmName.SHA256
        );

        // The expected MAC lives on the stack and is zeroed when expectedLifetime is disposed.
        Span<byte> expected = stackalloc byte[HMACSHA256.HashSizeInBytes];
        using var expectedLifetime = expected.GetSecureLifetime();
        HMACSHA256.HashData(key, payload, expected);

        // Constant time, so the comparison doesn't reveal where the MACs differ.
        return CryptographicOperations.FixedTimeEquals(expected, signature);
    }
}
```
<!-- endSnippet -->

See [Choosing a type](#choosing-a-type) for the other buffers.

## Choosing a type

Pick the row that matches your data and where the buffer lives. `Rent` and the `Create…` methods are on `BufferFactory`, `GetSecureLifetime` is an extension method on `Span<T>`, and the other rows are types.

### For secrets

Each of these zeroes its memory on dispose, and all but `GetSecureLifetime`, which wraps memory you already have, pin it so the GC never copies it. `Rent`, `CreatePooledBufferWriter`, `RentRandom`, `RentBytes`, `RentChars`, `RentDecoded`, `RentEncoded`, the growable buffers and `PooledTextBuilder` take `isSensitive: true`, and so do `WriteEncoded` and `WriteDecoded` given a `ReadOnlySequence<T>`, for the buffer that joins its segments; `SecureMemoryPool<T>`, `CreatePinnedArray`, `GetSecureLifetime` and `Secret.Create` take no such argument, because they always give you the secure kind.

| API | Use it when | Pooled |
|---|---|---|
| `Rent` | You need a temporary buffer for a key, password or other secret | Yes¹ |
| `CreatePooledBufferWriter` | You write a secret whose length you don't know up front | Yes¹ |
| `RentRandom`, `RentBytes`, `RentDecoded` | You make a key from random bytes, text, Base64 or hex | Yes¹ |
| `CreateContiguousBufferWriter` | You write a secret of unknown length that must end up in one span | Yes¹ |
| `CreatePooledStream` | An API writes or reads the secret through a `Stream` | Yes¹ |
| `PooledTextBuilder` | You build secret text from parts | Yes¹ |
| `Secret<T>` | You keep a secret in a field without it reaching a log | Yes¹ |
| `SecureMemoryPool<T>` | An API takes a `MemoryPool<T>` | Yes¹ |
| `CreatePinnedArray` | An API needs a `T[]`, within one synchronous scope | No |
| `GetSecureLifetime` | You already have the memory, usually `stackalloc` | No |

¹ Up to 4096 bytes, `SecureMemoryPool<T>.PageSize`. A larger buffer gets its own pinned array, still zeroed on dispose.

### For other data

Nothing here is pinned or zeroed.

| API | Use it when | Pooled |
|---|---|---|
| `Rent`, `CreatePooledBufferWriter` | You want pooled buffers: pass `isSensitive: false` | Yes |
| `CreateContiguousBufferWriter`, `CreatePooledStream`, `PooledTextBuilder` | You want a pooled buffer that grows: pass `isSensitive: false` | Yes |
| `CreateArrayBufferWriter` | You want a simple growable writer | No |
| `FixedSpanBufferWriter<T>` | You write into a fixed-size span, such as `stackalloc`, in synchronous code | No |
| `FixedMemoryBufferWriter<T>` | You write into fixed-size `Memory<T>` and keep the writer in a field or across `await` | No |

## Usage

### Secure memory

#### BufferFactory

The entry point. `isSensitive: true` takes buffers from `SecureMemoryPool<T>` (pinned, zeroed on dispose), while `isSensitive: false` takes them from `MemoryPool<T>.Shared` (neither). `Rent` hands back a span sliced to exactly the requested length.

<!-- snippet: BufferFactory -->
```cs
// A pooled buffer that is pinned and zeroed on dispose, sliced to exactly 256 bytes.
using var owner = BufferFactory.Rent(256, isSensitive: true, out Span<byte> buffer);

// A pinned array, for an API that needs a byte[].
using var lifetime = BufferFactory.CreatePinnedArray(128);
byte[] array = lifetime;

// A writer for a secret of unknown length, built from pinned, pooled segments.
using var writer = BufferFactory.CreatePooledBufferWriter(isSensitive: true);
"payload"u8.CopyTo(writer.GetSpan(7));
writer.Advance(7);

// A growable writer for data that isn't secret.
ArrayBufferWriter<byte> arrayWriter = BufferFactory.CreateArrayBufferWriter(1024);
```
<!-- endSnippet -->

#### SecureMemoryPool&lt;T&gt;

A `MemoryPool<T>` whose buffers are pinned and zeroed with `CryptographicOperations.ZeroMemory` when returned. After a garbage collection, on the finalizer thread, it drops its cached buffers when the memory load is at or above `HighPressureThreshold` (default 0.9) times the GC's high memory load threshold. That check follows every generation 2 collection, and the first one or two after the pool is created can follow a generation 0 or 1 collection.

`SecureMemoryPool<T>.Shared` serves the whole process, so its `Dispose` does nothing; dispose only a pool you create.

<!-- snippet: SecureMemoryPool -->
```cs
using IMemoryOwner<byte> owner = SecureMemoryPool<byte>.Shared.Rent(1024);
Memory<byte> memory = owner.Memory; // at least 1024 bytes: slice it to the length you need
```
<!-- endSnippet -->

#### SecureArrayLifetime&lt;T&gt; and SecureSpanLifetime&lt;T&gt;

`ref struct`s that zero their memory on `Dispose`. `SecureArrayLifetime<T>` allocates a pinned array, while `SecureSpanLifetime<T>` wraps memory you already have and doesn't pin it.

<!-- snippet: SecureLifetime -->
```cs
// A pinned array, zeroed when lifetime is disposed.
using var lifetime = SecureArrayLifetime<byte>.Create(256);
Span<byte> buffer = lifetime;

// Memory you already have, zeroed when secure is disposed.
Span<byte> stackBuffer = stackalloc byte[128];
using var secure = stackBuffer.GetSecureLifetime();
```
<!-- endSnippet -->

#### Random bytes

`BufferFactory.RentRandom` fills a rented buffer from `RandomNumberGenerator`.

<!-- snippet: RandomKey -->
```cs
// 32 random bytes in a pinned, pooled buffer that is zeroed on dispose.
using var owner = BufferFactory.RentRandom(32, isSensitive: true, out Span<byte> key);
```
<!-- endSnippet -->

### Buffer writers

#### FixedSpanBufferWriter&lt;T&gt;

A `ref struct` `IBufferWriter<T>` over a span you supply. `GetSpan` or `Advance` past its capacity throws `InvalidOperationException`.

<!-- snippet: FixedSpanBufferWriter -->
```cs
Span<byte> buffer = stackalloc byte[256];
var writer = new FixedSpanBufferWriter<byte>(buffer);

"abcd"u8.CopyTo(writer.GetSpan(4));
writer.Advance(4);
ReadOnlySpan<byte> written = writer.WrittenSpan;
```
<!-- endSnippet -->

#### FixedMemoryBufferWriter&lt;T&gt;

The same over `Memory<T>`, as a class you can keep in a field or use across `await`.

<!-- snippet: FixedMemoryBufferWriter -->
```cs
var writer = new FixedMemoryBufferWriter<byte>(new byte[256]);
using (var json = new Utf8JsonWriter(writer))
{
    JsonSerializer.Serialize(json, new { Id = 42, Name = "example" });
}
await stream.WriteAsync(writer.WrittenMemory);
```
<!-- endSnippet -->

### Growable buffers

#### ContiguousBufferWriter&lt;T&gt;

An `IBufferWriter<T>` from `BufferFactory.CreateContiguousBufferWriter` that keeps its data in one span. With `isSensitive: true`, it zeroes each buffer it outgrows.

<!-- snippet: ContiguousWriter -->
```cs
using var writer = BufferFactory.CreateContiguousBufferWriter(isSensitive: true);
using (var json = new Utf8JsonWriter(writer))
{
    JsonSerializer.Serialize(json, new { Id = 42 });
}

// The written data is always one span, so it can be hashed without a copy.
byte[] hash = SHA256.HashData(writer.WrittenSpan);
```
<!-- endSnippet -->

#### PooledMemoryStream

A seekable, read-write `Stream` over one pooled buffer, from `BufferFactory.CreatePooledStream`. With `isSensitive: true`, it zeroes the buffers it outgrows and the bytes `SetLength` cuts off.

<!-- snippet: PooledStream -->
```cs
using var stream = BufferFactory.CreatePooledStream(isSensitive: true);
stream.Write("payload"u8);
stream.Position = 0;

Span<byte> buffer = stackalloc byte[7];
int read = stream.Read(buffer);
```
<!-- endSnippet -->

#### PooledTextBuilder

A `ref struct` text builder that can start in a `stackalloc` span. It can't cross an `await`, you must never copy it, and `ToString()` makes a `string` that can't be zeroed.

<!-- snippet: TextBuilder -->
```cs
// Starts in a stack buffer, and moves to a pooled one only if the text outgrows it.
Span<char> start = stackalloc char[64];
using var builder = new PooledTextBuilder(start, isSensitive: true);
builder.Append("token-");
builder.Append(42);
ReadOnlySpan<char> text = builder.WrittenSpan;
```
<!-- endSnippet -->

### Sequences

#### MemorySegment&lt;T&gt;

Chains memory blocks into a `ReadOnlySequence<T>`.

<!-- snippet: MemorySegment -->
```cs
var first = new MemorySegment<byte>((byte[])[1, 2, 3]);
var last = first.Append((byte[])[4, 5, 6]);
var sequence = new ReadOnlySequence<byte>(first, 0, last, last.Memory.Length);
// sequence holds 1, 2, 3, 4, 5, 6
```
<!-- endSnippet -->

#### SequenceExtensions and RefSpanLease&lt;T&gt;

`GetSpanLease` returns a `RefSpanLease<T>`, a span paired with the owner to dispose. Disposing the lease leaves the writer valid when its data is in one segment; when it spans several segments, it only releases the rented copy.

<!-- snippet: GetSpanLease -->
```cs
using var writer = BufferFactory.CreatePooledBufferWriter(isSensitive: true);
writer.Write("payload"u8);

// No copy when the data is in one segment; otherwise it is copied into a rented buffer.
using (var lease = writer.GetSpanLease(isSensitive: true))
{
    Process(lease.Span);
}
```
<!-- endSnippet -->

`ConsumeAsContiguousSpan` takes ownership of the data and returns its owner.

<!-- snippet: ConsumeAsContiguousSpan -->
```cs
using var writer = BufferFactory.CreatePooledBufferWriter(isSensitive: true);
writer.Write("payload"u8);

// owner now owns the data; don't use writer again.
using var owner = writer.ConsumeAsContiguousSpan(
    isSensitive: true,
    out ReadOnlySpan<byte> span
);
Process(span);
```
<!-- endSnippet -->

#### ReadOnlySequence&lt;T&gt; leases

`GetSpanLease` also works on a `ReadOnlySequence<T>`. It reads the sequence as one span and copies only when the sequence spans several segments.

<!-- snippet: ReadOnlySequenceLease -->
```cs
byte[] head = "pay"u8.ToArray();
byte[] tail = "load"u8.ToArray();
var first = new MemorySegment<byte>(head);
var last = first.Append(tail);
var sequence = new ReadOnlySequence<byte>(first, 0, last, last.Memory.Length);

// The data spans two segments, so it is copied into a rented buffer.
using var lease = sequence.GetSpanLease(isSensitive: true);
Process(lease.Span);
```
<!-- endSnippet -->

#### EmptyMemory&lt;T&gt;

A shared, empty `IMemoryOwner<T>` whose `Dispose` does nothing.

<!-- snippet: EmptyMemory -->
```cs
IMemoryOwner<byte> empty = EmptyMemory<byte>.Singleton;
```
<!-- endSnippet -->

### String splitting

`StringSegments.Split` and the `SplitSegments` extension split a `string` or `ReadOnlyMemory<char>` on a `char` or a string separator, optionally with a `StringComparison`, without copying substrings: each segment's `Memory` is a slice of the original, and the result is an `IReadOnlyCollection<ReadOnlySequenceSegment<char>>`. It isn't zero-allocation: it allocates one small segment object per piece. A separator that matches no text, such as an empty one, returns one segment that holds the whole value, as `string.Split(string)` does.

<!-- snippet: StringSegments -->
```cs
foreach (var segment in "one,two,three".SplitSegments(','))
{
    Console.WriteLine(segment.Memory.ToString());
}

StringSegments segments = StringSegments.Split(
    "aSEPbSEPc",
    "sep",
    StringComparison.OrdinalIgnoreCase
);
int count = segments.Count; // 3
```
<!-- endSnippet -->

### Secure encoding

`SecureEncoding.UTF8` and `SecureEncoding.ASCII` throw `DecoderFallbackException` or `EncoderFallbackException` on invalid input instead of substituting U+FFFD or `?`. `SecureEncoding.UTF8` writes no byte order mark.

<!-- snippet: SecureEncoding -->
```cs
byte[] bytes = SecureEncoding.UTF8.GetBytes("Hello, World!");
string text = SecureEncoding.UTF8.GetString(bytes);

// Invalid UTF-8 throws instead of decoding to U+FFFD, so untrusted input can be rejected.
bool isValid;
try
{
    SecureEncoding.UTF8.GetString((byte[])[0xC3, 0x28]);
    isValid = true;
}
catch (DecoderFallbackException)
{
    isValid = false;
}
```
<!-- endSnippet -->

#### Text to and from a rented buffer

`RentBytes` and `RentChars` on an `Encoding` encode or decode into a rented buffer of the exact length, so a secret never passes through a `string` or an unpooled array.

<!-- snippet: EncodeText -->
```cs
// Encode text to UTF-8 bytes in a rented buffer, and decode the bytes back to chars.
using var bytesOwner = SecureEncoding.UTF8.RentBytes(
    "secret",
    isSensitive: true,
    out Span<byte> utf8
);
using var charsOwner = SecureEncoding.UTF8.RentChars(
    utf8,
    isSensitive: true,
    out Span<char> chars
);
```
<!-- endSnippet -->

#### Base64, Base64url and hex

`BinaryTextEncoding.RentDecoded` and `RentEncoded` convert between bytes and Base64, Base64url, upper or lower case hex, or Base32 text, with `BinaryTextFormat` choosing the format. `Base64UrlStrict` decodes only the canonical unpadded Base64url JOSE requires, and refuses `=` padding, whitespace and unused bits set in the last character. `Base32` writes the unpadded RFC 4648 text an authenticator app reads as a TOTP secret, and decodes its letters in either case. Invalid text throws `FormatException` after the rental is returned.

<!-- snippet: DecodeBinaryText -->
```cs
// Decode Base64Url text to bytes, then encode the bytes as lowercase hex.
using var bytesOwner = BinaryTextEncoding.RentDecoded(
    "-_8B",
    BinaryTextFormat.Base64Url,
    isSensitive: true,
    out Span<byte> bytes
);
using var textOwner = BinaryTextEncoding.RentEncoded(
    bytes,
    BinaryTextFormat.HexLower,
    isSensitive: true,
    out Span<char> hex
);
```
<!-- endSnippet -->

`WriteEncoded` and `WriteDecoded` write to an `IBufferWriter<T>` you pass instead, such as a writer from `BufferFactory` or, for decoded bytes, a `PipeWriter`, from a span or a `ReadOnlySequence<T>`, and return the number of characters or bytes written. Invalid text throws `FormatException` with the writer not advanced and the span it handed out zeroed. They zero nothing they write, so give a secret a writer created with `isSensitive: true`.

<!-- snippet: WriteBinaryText -->
```cs
// Encode bytes as Base64url into one writer, then decode the text into another.
using var textWriter = BufferFactory.CreateContiguousBufferWriter<char>(isSensitive: true);
var charCount = BinaryTextEncoding.WriteEncoded(
    [0xFB, 0xFF, 0x01],
    BinaryTextFormat.Base64Url,
    textWriter
);
using var bytesWriter = BufferFactory.CreatePooledBufferWriter(isSensitive: true);
var byteCount = BinaryTextEncoding.WriteDecoded(
    textWriter.WrittenSpan,
    BinaryTextFormat.Base64UrlStrict,
    bytesWriter
);
```
<!-- endSnippet -->

Each also takes a writer of any type by `ref`, so a ref struct writer such as `FixedSpanBufferWriter<T>` works too, and so does a span through `GetFixedBufferWriter()`:

<!-- snippet: WriteBinaryTextToSpan -->
```cs
// Encode bytes as hex into a stack buffer: pass the ref struct writer by ref.
Span<char> buffer = stackalloc char[6];
var writer = buffer.GetFixedBufferWriter();
var count = BinaryTextEncoding.WriteEncoded(
    [0xFB, 0xFF, 0x01],
    BinaryTextFormat.HexUpper,
    ref writer
);
```
<!-- endSnippet -->

`IsValid` checks text without decoding it or throwing. `GetEncodedLength`, `GetMaxDecodedLength` and `GetDecodedLength` size a buffer: the last is exact for `Base64UrlStrict`, hex and `Base32`, whose length fixes the count, and throws for `Base64` and `Base64Url`, which are sized with `GetMaxDecodedLength` and the count written. `TryEncode` and `TryDecode` fill a span you pass and return `false` only when it is too short, writing nothing then; invalid text throws `FormatException` with the span zeroed.

<!-- snippet: CheckAndDecodeBinaryText -->
```cs
// Check strict Base64url text, then decode it into a stack buffer that is zeroed on dispose.
const string text = "-_8B";
var isValid = BinaryTextEncoding.IsValid(text, BinaryTextFormat.Base64UrlStrict);
var length = BinaryTextEncoding.GetDecodedLength(
    text.Length,
    BinaryTextFormat.Base64UrlStrict
);
Span<byte> key = stackalloc byte[length];
using var keyLifetime = key.GetSecureLifetime();
var isDecoded = BinaryTextEncoding.TryDecode(
    text,
    BinaryTextFormat.Base64UrlStrict,
    key,
    out var count
);
```
<!-- endSnippet -->

`IsValidUtf8`, `TryEncodeUtf8`, `TryDecodeUtf8`, `WriteEncodedUtf8` and `WriteDecodedUtf8` do the same for UTF-8 text, such as a JSON value's bytes, and accept and write exactly the text the character forms do.

<!-- snippet: Utf8BinaryText -->
```cs
// Decode UTF-8 text into a sensitive writer, and encode a hash as UTF-8 hex.
using var keyWriter = BufferFactory.CreatePooledBufferWriter(isSensitive: true);
var keyLength = BinaryTextEncoding.WriteDecodedUtf8(
    "-_8B"u8,
    BinaryTextFormat.Base64UrlStrict,
    keyWriter
);
var hash = SHA256.HashData("data"u8);
Span<byte> hex = stackalloc byte[64];
var isEncoded = BinaryTextEncoding.TryEncodeUtf8(
    hash,
    BinaryTextFormat.HexLower,
    hex,
    out var hexLength
);
```
<!-- endSnippet -->

`EncodeToString` and `DecodeToArray` return a `string` or a `byte[]`, which nothing zeroes, for public values such as a thumbprint, a hash or an identifier.

<!-- snippet: PublicBinaryText -->
```cs
// A hash is public: keep its text as a string, and its bytes as an array.
var hash = SHA256.HashData("data"u8);
var thumbprint = BinaryTextEncoding.EncodeToString(hash, BinaryTextFormat.Base64UrlStrict);
byte[] decodedHash = BinaryTextEncoding.DecodeToArray(
    thumbprint,
    BinaryTextFormat.Base64UrlStrict
);
```
<!-- endSnippet -->

### Secret holder

#### Secret&lt;T&gt;

`Secret.Create` copies a secret into a pinned, pooled buffer that `Dispose` zeroes, and returns a `Secret<T>` that you keep in a field. `ToString()` and the debugger show `[REDACTED]`, so the value doesn't reach a log; `Reveal()` reads it. `Equals` compares in fixed time.

<!-- snippet: SecretHolder -->
```cs
using var secret = Secret.Create("hunter2"u8);
ReadOnlySpan<byte> value = secret.Reveal();
string text = secret.ToString(); // [REDACTED]
```
<!-- endSnippet -->

### Metrics

`SecureMemoryPool<T>` reports its rentals, returns and trimmed buffers through a `System.Diagnostics.Metrics` meter named by `BufferMetrics.MeterName`. [docs/metrics.md](docs/metrics.md) lists each instrument. Subscribe to the meter by that name, with OpenTelemetry's `AddMeter(BufferMetrics.MeterName)` or a `MeterListener`:

<!-- snippet: PoolMetrics -->
```cs
var totals = new ConcurrentDictionary<string, long>();

using var listener = new MeterListener();
listener.InstrumentPublished = (instrument, l) =>
{
    if (instrument.Meter.Name == BufferMetrics.MeterName)
    {
        l.EnableMeasurementEvents(instrument);
    }
};
listener.SetMeasurementEventCallback<long>(
    (instrument, value, tags, state) =>
        totals.AddOrUpdate(instrument.Name, value, (_, total) => total + value)
);
listener.Start();
```
<!-- endSnippet -->

### CryptographicOperations extensions

`ZeroMemory<T>` and `FixedTimeEquals<T>` work on spans of any unmanaged type, a value type without reference fields at any depth; a `T` with references doesn't compile. These are C# 14 extension members on `CryptographicOperations`, which a project compiles with by default on any framework this package targets; a project that sets an older `LangVersion` calls them on `CryptographicOperationsExtensions` instead, as the sample's last line does.

<!-- snippet: CryptographicOperations -->
```cs
Span<int> sensitiveData = stackalloc int[4];
// ... use the sensitive data ...
CryptographicOperations.ZeroMemory(sensitiveData);

ReadOnlySpan<ulong> computed = ComputeMac(data);
ReadOnlySpan<ulong> expected = GetExpectedMac();
bool isValid = CryptographicOperations.FixedTimeEquals(computed, expected);

// The same methods, callable from any C# version:
CryptographicOperationsExtensions.ZeroMemory(sensitiveData);
```
<!-- endSnippet -->

## Security notes

### Pinning

- Does: sensitive buffers come from `GC.AllocateUninitializedArray<T>(length, pinned: true)` on the Pinned Object Heap, so the GC never moves them and leaves no stale copy at an old address, and native code can rely on the address.
- Does not: lock the memory into RAM. The OS can still write it to a page file, swap or hibernation file.
- Does not: hide the memory from a debugger, a crash dump, or another process that can read this one's memory.
- `SecureSpanLifetime<T>` doesn't pin.

### Zeroing

- Does: `Dispose` zeroes the whole underlying buffer with `CryptographicOperations.ZeroMemory`, which the JIT doesn't remove. That includes the part beyond the slice `Rent` returned.
- Does: zero a pooled buffer before another caller can rent it.
- Does: with `isSensitive: true`, the growable writer, stream and text builder zero each buffer they outgrow.
- Does not: run without `Dispose`. There is no finalizer, so always use `using`.
- Does not: clear copies, such as a `string`, a `ToArray()` result, or a buffer rented with `isSensitive: false`.
- A newly allocated buffer is not zeroed when rented, so write before you read.
- Using a span after its owner is disposed is a bug. For a pooled buffer, from `Rent`, `CreatePooledBufferWriter` or `SecureMemoryPool<T>`, the span can read and write memory the pool has since rented to another caller. A `SecureArrayLifetime<T>`'s array and the memory under a `SecureSpanLifetime<T>` belong to no pool: the span still reaches the same memory, which `Dispose` zeroed.

### Comparing and encoding

- `FixedTimeEquals` takes the same time for any contents of equal length, but returns `false` at once when the lengths differ, so it doesn't hide the length.
- A `string` decoded with `SecureEncoding` can't be zeroed. Decode a secret into a sensitive buffer with `GetChars(ReadOnlySpan<byte>, Span<char>)` instead.
- `EncodeToString` and `DecodeToArray` return a `string` or a `byte[]` that can't be zeroed: keep them for public values, and decode a secret with `RentDecoded`, `WriteDecoded` or `TryDecode`.
- `Secret<T>.ToString()` and the debugger show `[REDACTED]`; `Equals` compares in fixed time and reveals only the length.

### References

- [Pinned Object Heap (POH)](https://devblogs.microsoft.com/dotnet/internals-of-the-poh/)
- [Character Encoding with Exception Fallback](https://learn.microsoft.com/en-us/dotnet/standard/base-types/character-encoding#exception-fallback)
- [CryptographicOperations.ZeroMemory](https://learn.microsoft.com/dotnet/api/system.security.cryptography.cryptographicoperations.zeromemory)

## Project

<!-- template:readme-project -->
- [Documentation site](https://buffers.ncode.io/): the guides and the API reference.
- [Issues](https://github.com/NCodeGroup/Buffers/issues): report a bug or ask for a feature.
- [CONTRIBUTING.md](CONTRIBUTING.md): how to set up, build, test and propose a change.
- [SECURITY.md](SECURITY.md): how to report a vulnerability privately.
- [CODE_OF_CONDUCT.md](CODE_OF_CONDUCT.md), [GOVERNANCE.md](GOVERNANCE.md) and [ROADMAP.md](ROADMAP.md): how we work together, who decides, and where the project is going.
- [docs/architecture.md](docs/architecture.md) and [docs/assurance-case.md](docs/assurance-case.md): how the project is built, and why it meets its security requirements.
- [docs/decisions/](docs/decisions/README.md): the decisions behind the design, the project's and the template's.
- [docs/replies.md](docs/replies.md): the replies the maintainers post to people outside the project.
- [CHANGELOG.md](CHANGELOG.md): in the Keep a Changelog format, what changed in each release.
- [LICENSE.txt](LICENSE.txt): the license.
<!-- /template:readme-project -->
