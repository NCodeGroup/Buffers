// Copyright © NCode Group
// SPDX-License-Identifier: Apache-2.0

using System.Text;

namespace NCode.Buffers.Tests;

public class Base32CodecTests
{
    // The test vectors of RFC 4648 section 10, with the padding taken off.
    public static TheoryData<string, string> Vectors =>
        new()
        {
            { "", "" },
            { "f", "MY" },
            { "fo", "MZXQ" },
            { "foo", "MZXW6" },
            { "foob", "MZXW6YQ" },
            { "fooba", "MZXW6YTB" },
            { "foobar", "MZXW6YTBOI" },
            // The SHA-1 secret of RFC 6238 appendix B.
            { "12345678901234567890", "GEZDGNBVGY3TQOJQGEZDGNBVGY3TQOJQ" },
        };

    public static TheoryData<string> InvalidTexts =>
        new()
        {
            "MY======",
            "MZXW6 YQ",
            "MZXW6YQ\n",
            "MZ0Q",
            "MZ1Q",
            "MZ8Q",
            "MZ=Q",
            "MZX\u00c9",
            "M",
            "MZX",
            "MZXW6Y",
            "MZ",
            "MZXR",
            "MZXW7",
            "MZXW6YR",
        };

    #region GetEncodedLength Tests

    [Theory]
    [InlineData(0, 0)]
    [InlineData(1, 2)]
    [InlineData(2, 4)]
    [InlineData(3, 5)]
    [InlineData(4, 7)]
    [InlineData(5, 8)]
    [InlineData(Base32Codec.MaxByteCount, int.MaxValue)]
    public void GetEncodedLength_ByteCount_ReturnsOneCharacterForEveryFiveBitsRoundedUp(
        int byteCount,
        int expected
    )
    {
        var actual = Base32Codec.GetEncodedLength(byteCount);

        Assert.Equal(expected, actual);
    }

    #endregion

    #region GetMaxDecodedLength Tests

    [Theory]
    [InlineData(0, 0)]
    [InlineData(2, 1)]
    [InlineData(4, 2)]
    [InlineData(5, 3)]
    [InlineData(7, 4)]
    [InlineData(8, 5)]
    [InlineData(int.MaxValue, 1_342_177_279)]
    public void GetMaxDecodedLength_TextLength_ReturnsTheWholeBytes(int textLength, int expected)
    {
        var actual = Base32Codec.GetMaxDecodedLength(textLength);

        Assert.Equal(expected, actual);
    }

    #endregion

    #region IsValidLength Tests

    [Theory]
    [InlineData(0, true)]
    [InlineData(1, false)]
    [InlineData(2, true)]
    [InlineData(3, false)]
    [InlineData(4, true)]
    [InlineData(5, true)]
    [InlineData(6, false)]
    [InlineData(7, true)]
    [InlineData(8, true)]
    [InlineData(9, false)]
    public void IsValidLength_TextLength_RefusesOneThreeOrSixOverAWholeGroup(
        int textLength,
        bool expected
    )
    {
        var actual = Base32Codec.IsValidLength(textLength);

        Assert.Equal(expected, actual);
    }

    #endregion

    #region IsValid Tests

    [Theory]
    [MemberData(nameof(Vectors))]
    public void IsValid_VectorText_ReturnsTrueAndTheByteCount(string value, string text)
    {
        var valid = Base32Codec.IsValid<char>(text, out var decodedLength);

        Assert.True(valid);
        Assert.Equal(value.Length, decodedLength);
    }

    [Theory]
    [MemberData(nameof(Vectors))]
    public void IsValid_LowercaseVectorText_ReturnsTrue(string value, string text)
    {
        var lowercase = text.ToLowerInvariant();

        var valid = Base32Codec.IsValid<char>(lowercase, out var decodedLength);

        Assert.True(valid);
        Assert.Equal(value.Length, decodedLength);
    }

    [Theory]
    [MemberData(nameof(InvalidTexts))]
    public void IsValid_InvalidText_ReturnsFalseAndZero(string text)
    {
        var valid = Base32Codec.IsValid<char>(text, out var decodedLength);

        Assert.False(valid);
        Assert.Equal(0, decodedLength);
    }

    [Fact]
    public void IsValid_Utf8VectorText_ReturnsTrue()
    {
        var valid = Base32Codec.IsValid("MZXW6YTBOI"u8, out var decodedLength);

        Assert.True(valid);
        Assert.Equal(6, decodedLength);
    }

    [Fact]
    public void IsValid_Utf8TextWithPadding_ReturnsFalse()
    {
        var valid = Base32Codec.IsValid("MZXW6YQ="u8, out _);

        Assert.False(valid);
    }

    [Fact]
    public void IsValid_CharacterWhoseLowByteIsInTheAlphabet_ReturnsFalse()
    {
        const string text = "MZ\u0141Q";

        var valid = Base32Codec.IsValid<char>(text, out _);

        Assert.False(valid);
    }

    #endregion

    #region TryDecode Tests

    [Theory]
    [MemberData(nameof(Vectors))]
    public void TryDecode_VectorText_WritesTheBytes(string value, string text)
    {
        var destination = new byte[value.Length];

        var success = Base32Codec.TryDecode(text, destination, out var bytesWritten);

        Assert.True(success);
        Assert.Equal(value.Length, bytesWritten);
        var decoded = Encoding.ASCII.GetString(destination);
        Assert.Equal(value, decoded);
    }

    [Theory]
    [MemberData(nameof(InvalidTexts))]
    public void TryDecode_InvalidText_ReturnsFalseAndLeavesTheDestination(string text)
    {
        byte[] destination = [0xAA, 0xAA, 0xAA, 0xAA, 0xAA, 0xAA, 0xAA, 0xAA];

        var success = Base32Codec.TryDecode(text, destination, out var bytesWritten);

        Assert.False(success);
        Assert.Equal(0, bytesWritten);
        Assert.All(destination, value => Assert.Equal(0xAA, value));
    }

    [Fact]
    public void TryDecode_DestinationTooShort_ReturnsFalseAndLeavesTheDestination()
    {
        byte[] destination = [0xAA, 0xAA];

        var success = Base32Codec.TryDecode("MZXW6", destination, out var bytesWritten);

        Assert.False(success);
        Assert.Equal(0, bytesWritten);
        Assert.Equal([0xAA, 0xAA], destination);
    }

    [Fact]
    public void TryDecode_EveryByteValue_RoundTrips()
    {
        var bytes = new byte[256];
        for (var i = 0; i < bytes.Length; i++)
        {
            bytes[i] = (byte)i;
        }

        var length = Base32Codec.GetEncodedLength(bytes.Length);
        var text = new char[length];
        Base32Codec.Encode<char>(bytes, text);
        var decoded = new byte[bytes.Length];

        var success = Base32Codec.TryDecode(text, decoded, out var bytesWritten);

        Assert.True(success);
        Assert.Equal(bytes.Length, bytesWritten);
        Assert.Equal(bytes, decoded);
    }

    #endregion

    #region Encode Tests

    [Theory]
    [MemberData(nameof(Vectors))]
    public void Encode_VectorBytes_WritesTheText(string value, string text)
    {
        var bytes = Encoding.ASCII.GetBytes(value);
        var destination = new char[text.Length];

        var written = Base32Codec.Encode<char>(bytes, destination);

        Assert.Equal(text.Length, written);
        var actual = new string(destination);
        Assert.Equal(text, actual);
    }

    [Theory]
    [MemberData(nameof(Vectors))]
    public void Encode_VectorBytesAsUtf8_WritesTheTextsBytes(string value, string text)
    {
        var bytes = Encoding.ASCII.GetBytes(value);
        var expected = Encoding.ASCII.GetBytes(text);
        var destination = new byte[text.Length];

        var written = Base32Codec.Encode<byte>(bytes, destination);

        Assert.Equal(text.Length, written);
        Assert.Equal(expected, destination);
    }

    #endregion
}
