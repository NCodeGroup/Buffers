// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Buffers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using NCode.Buffers;

namespace SiteSamples.Guides;

// The samples of docs/site/guides/encode-a-secret.mdx. The site's build includes each begin-snippet region in the
// page by its key (ADR-1010).
public class EncodeASecretSamples
{
    [Fact]
    public void SiteEncodeSecretUsualSample_Runs()
    {
        string text = Convert.ToBase64String([0x01, 0x02, 0x03, 0x04]);
        const string passwordText = "correct horse";

        // begin-snippet: SiteEncodeSecretUsual
        // Three arrays nothing zeroes.
        byte[] key = Convert.FromBase64String(text);
        byte[] password = Encoding.UTF8.GetBytes(passwordText);
        byte[] nonce = RandomNumberGenerator.GetBytes(12);
        // end-snippet

        SecretAssert.Equal([0x01, 0x02, 0x03, 0x04], key);
        SecretAssert.Equal("correct horse"u8, password);
        Assert.Equal(12, nonce.Length);
    }

    [Fact]
    public void SiteEncodeSecretDecodeKeySample_Runs()
    {
        string text = Convert
            .ToBase64String([0xFB, 0xFF, 0xFE, 0x01])
            .TrimEnd('=')
            .Replace('+', '-')
            .Replace('/', '_');

        // begin-snippet: SiteEncodeSecretDecodeKey
        // The key is Base64url text, as a JWK holds it, decoded into a buffer that is zeroed on dispose.
        using var keyOwner = BinaryTextEncoding.RentDecoded(
            text,
            BinaryTextFormat.Base64Url,
            isSensitive: true,
            out Span<byte> key
        );
        // end-snippet

        Assert.Equal("-__-AQ", text);
        SecretAssert.Equal([0xFB, 0xFF, 0xFE, 0x01], key);
    }

    [Fact]
    public void SiteEncodeSecretPasswordBytesSample_Runs()
    {
        const string password = "correct horse";

        // begin-snippet: SiteEncodeSecretPasswordBytes
        // The password's bytes are strict UTF-8 in a buffer that is zeroed on dispose.
        using var passwordOwner = SecureEncoding.UTF8.RentBytes(
            password,
            isSensitive: true,
            out Span<byte> passwordBytes
        );
        // end-snippet

        SecretAssert.Equal("correct horse"u8, passwordBytes);
    }

    [Fact]
    public void SiteEncodeSecretRandomKeySample_Runs()
    {
        // begin-snippet: SiteEncodeSecretRandomKey
        // A random key and its Base64url text, each in a buffer that is zeroed on dispose.
        using var keyOwner = BufferFactory.RentRandom(
            32,
            isSensitive: true,
            out Span<byte> key
        );
        using var textOwner = BinaryTextEncoding.RentEncoded(
            key,
            BinaryTextFormat.Base64Url,
            isSensitive: true,
            out Span<char> text
        );
        // end-snippet

        Assert.Equal(32, key.Length);
        Assert.Equal(43, text.Length);

        using var decodedOwner = BinaryTextEncoding.RentDecoded(
            text,
            BinaryTextFormat.Base64Url,
            isSensitive: true,
            out Span<byte> decoded
        );
        SecretAssert.Equal(key, decoded);
    }

    [Fact]
    public void SiteEncodeSecretRandomTextSample_Runs()
    {
        // begin-snippet: SiteEncodeSecretRandomText
        // A random token as Base64url text in one call, in a secret that is zeroed on dispose.
        using var token = BinaryTextEncoding.CreateRandomSecret(
            32,
            BinaryTextFormat.Base64Url
        );

        // A random nonce that is not secret, as a string.
        var nonce = BinaryTextEncoding.CreateRandomString(16, BinaryTextFormat.HexLower);
        // end-snippet

        var tokenText = token.Reveal();
        var isTokenValid = BinaryTextEncoding.IsValid(
            tokenText,
            BinaryTextFormat.Base64Url
        );
        Assert.Equal(43, tokenText.Length);
        Assert.True(isTokenValid);
        Assert.Equal(32, nonce.Length);
    }

    [Fact]
    public void SiteEncodeSecretRandomIntoSpanSample_Runs()
    {
        // begin-snippet: SiteEncodeSecretRandomIntoSpan
        // A random key as UTF-8 Base64url text, written into a span you own and zero.
        var length = BinaryTextEncoding.GetEncodedLength(32, BinaryTextFormat.Base64Url);
        Span<byte> utf8 = stackalloc byte[length];
        using var utf8Lifetime = utf8.GetSecureLifetime();

        var isWritten = BinaryTextEncoding.TryCreateRandomUtf8(
            32,
            BinaryTextFormat.Base64Url,
            utf8,
            out var bytesWritten
        );
        // end-snippet

        var isValid = BinaryTextEncoding.IsValidUtf8(utf8, BinaryTextFormat.Base64Url);
        Assert.True(isWritten);
        Assert.Equal(43, bytesWritten);
        Assert.True(isValid);
    }

    [Fact]
    public void SiteEncodeSecretStrictBase64UrlSample_Runs()
    {
        const string text = "-__-AQ";

        // begin-snippet: SiteEncodeSecretStrictBase64Url
        // A JWK's key is unpadded Base64url with one spelling (RFC 7515); any other spelling throws.
        using var keyOwner = BinaryTextEncoding.RentDecoded(
            text,
            BinaryTextFormat.Base64UrlStrict,
            isSensitive: true,
            out Span<byte> key
        );
        // end-snippet

        SecretAssert.Equal([0xFB, 0xFF, 0xFE, 0x01], key);
        Assert.Throws<FormatException>(() =>
        {
            using var padded = BinaryTextEncoding.RentDecoded(
                "-__-AQ==",
                BinaryTextFormat.Base64UrlStrict,
                isSensitive: true,
                out Span<byte> _
            );
        });
    }

    [Fact]
    public void SiteEncodeSecretBase32Sample_Runs()
    {
        // begin-snippet: SiteEncodeSecretBase32
        // An authenticator app reads a TOTP secret as unpadded Base32 (RFC 4648).
        using var secretOwner = BufferFactory.RentRandom(
            20,
            isSensitive: true,
            out Span<byte> secret
        );
        using var textOwner = BinaryTextEncoding.RentEncoded(
            secret,
            BinaryTextFormat.Base32,
            isSensitive: true,
            out Span<char> text
        );
        // end-snippet

        var isValid = BinaryTextEncoding.IsValid(text, BinaryTextFormat.Base32);

        Assert.Equal(32, text.Length);
        Assert.True(isValid);
    }

    [Fact]
    public void SiteEncodeSecretWriteToWriterSample_Runs()
    {
        var head = "-__-".AsMemory();
        var tail = "AQ".AsMemory();
        var first = new MemorySegment<char>(head);
        var last = first.Append(tail);
        var text = new ReadOnlySequence<char>(first, 0, last, last.Memory.Length);

        // begin-snippet: SiteEncodeSecretWriteToWriter
        // Base64url text that arrived in segments, decoded into a writer that is zeroed on dispose.
        using var keyWriter = BufferFactory.CreatePooledBufferWriter(isSensitive: true);
        var keyLength = BinaryTextEncoding.WriteDecoded(
            text,
            BinaryTextFormat.Base64UrlStrict,
            isSensitive: true,
            keyWriter
        );
        // end-snippet

        var key = keyWriter.AsReadOnlySequence.ToArray();
        Assert.Equal(4, keyLength);
        SecretAssert.Equal([0xFB, 0xFF, 0xFE, 0x01], key);
    }

    [Fact]
    public void SiteEncodeSecretCheckAndDecodeSample_Runs()
    {
        const string text = "-__-AQ";

        // begin-snippet: SiteEncodeSecretCheckAndDecode
        // A JWK's key, checked, sized and decoded into a stack buffer that is zeroed on dispose.
        var isValid = BinaryTextEncoding.IsValid(text, BinaryTextFormat.Base64UrlStrict);
        Span<byte> key =
            stackalloc byte[
                BinaryTextEncoding.GetDecodedLength(
                    text.Length,
                    BinaryTextFormat.Base64UrlStrict
                )
            ];
        using var keyLifetime = key.GetSecureLifetime();
        var isDecoded = BinaryTextEncoding.TryDecode(
            text,
            BinaryTextFormat.Base64UrlStrict,
            key,
            out var keyLength
        );
        // end-snippet

        Assert.True(isValid);
        Assert.True(isDecoded);
        Assert.Equal(4, keyLength);
        SecretAssert.Equal([0xFB, 0xFF, 0xFE, 0x01], key);
    }

    [Fact]
    public void SiteEncodeSecretUtf8Sample_Runs()
    {
        var reader = new Utf8JsonReader("""{"k":"-__-AQ"}"""u8);
        reader.Read();
        reader.Read();
        reader.Read();
        Assert.Equal(JsonTokenType.String, reader.TokenType);

        // begin-snippet: SiteEncodeSecretUtf8
        // A JWK's "k" member, decoded from the JSON's UTF-8 bytes with no string in between.
        using var keyWriter = BufferFactory.CreatePooledBufferWriter(isSensitive: true);
        var keyLength = BinaryTextEncoding.WriteDecodedUtf8(
            reader.ValueSpan,
            BinaryTextFormat.Base64UrlStrict,
            keyWriter
        );
        // end-snippet

        var key = keyWriter.AsReadOnlySequence.ToArray();
        Assert.Equal(4, keyLength);
        SecretAssert.Equal([0xFB, 0xFF, 0xFE, 0x01], key);
    }

    [Fact]
    public void SiteEncodeSecretPublicValueSample_Runs()
    {
        // begin-snippet: SiteEncodeSecretPublicValue
        // A thumbprint is public, so its text is a string and its bytes an array.
        var hash = SHA256.HashData("-__-AQ"u8);
        var thumbprint = BinaryTextEncoding.EncodeToString(
            hash,
            BinaryTextFormat.Base64UrlStrict
        );
        byte[] decodedHash = BinaryTextEncoding.DecodeToArray(
            thumbprint,
            BinaryTextFormat.Base64UrlStrict
        );
        // end-snippet

        Assert.Equal(43, thumbprint.Length);
        Assert.Equal(32, decodedHash.Length);
    }

    [Fact]
    public void SiteEncodeSecretRejectInvalidSample_Runs()
    {
        // begin-snippet: SiteEncodeSecretRejectInvalid
        static bool IsValidKey(string text)
        {
            try
            {
                using var _ = BinaryTextEncoding.RentDecoded(
                    text,
                    BinaryTextFormat.Base64Url,
                    isSensitive: true,
                    out Span<byte> _
                );
                return true;
            }
            catch (FormatException)
            {
                return false;
            }
        }
        // end-snippet

        var acceptsKey = IsValidKey("-__-AQ");
        var acceptsText = IsValidKey("not base64url!");

        Assert.True(acceptsKey);
        Assert.False(acceptsText);
    }
}
