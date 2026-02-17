using InfoTrack.Utilities;
using Xunit;

namespace InfoTrack.Presentacion.Tests;

public class PhoneNormalizerTests
{
    [Theory]
    [InlineData(null, "")]
    [InlineData("", "")]
    [InlineData("   ", "")]
    [InlineData("abc", "")]
    // Actualizados para coincidir con el formato del Sandbox de Meta (54 + Area + 15 + Numero)
    [InlineData("+54 9 381 679-0844", "54381156790844")]
    [InlineData("54 9 3816790844", "54381156790844")]
    [InlineData("3816790844", "54381156790844")]
    [InlineData("0054 9 3816790844", "005493816790844")]
    public void NormalizeForWhatsapp_Works(string? input, string expected)
    {
        Assert.Equal(expected, PhoneNormalizer.NormalizeForWhatsapp(input));
    }
}

