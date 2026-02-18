using InfoTrack.Utilities;
using Xunit;

namespace InfoTrack.Presentacion.Tests;

public class PasswordHasherTests
{
    [Fact]
    public void HashForStorage_PrefixesWithBcrypt()
    {
        var hash = PasswordHasher.HashForStorage("example-password");
        Assert.StartsWith("bcrypt$", hash);
    }

    [Fact]
    public void VerifyAndMaybeUpgrade_VerifiesBcrypt_NoUpgrade()
    {
        var stored = PasswordHasher.HashForStorage("secret");
        var ok = PasswordHasher.VerifyAndMaybeUpgrade(stored, "secret", out var upgraded);
        Assert.True(ok);
        Assert.True(string.IsNullOrWhiteSpace(upgraded));
    }

    [Fact]
    public void VerifyAndMaybeUpgrade_VerifiesLegacySha256_AndUpgrades()
    {
        // Legacy DB stored SHA256 hex string (lower/upper case doesn't matter).
        var legacy = "2bb80d537b1da3e38bd30361aa855686bde0eacd7162fef6a25fe97bf527a25b"; // sha256("secret")
        var ok = PasswordHasher.VerifyAndMaybeUpgrade(legacy, "secret", out var upgraded);
        Assert.True(ok);
        Assert.NotNull(upgraded);
        Assert.StartsWith("bcrypt$", upgraded);

        // Upgraded hash should verify too.
        var ok2 = PasswordHasher.VerifyAndMaybeUpgrade(upgraded!, "secret", out var upgraded2);
        Assert.True(ok2);
        Assert.True(string.IsNullOrWhiteSpace(upgraded2));
    }

    [Fact]
    public void VerifyAndMaybeUpgrade_ReturnsFalse_OnMismatch()
    {
        var stored = PasswordHasher.HashForStorage("secret");
        var ok = PasswordHasher.VerifyAndMaybeUpgrade(stored, "wrong", out var upgraded);
        Assert.False(ok);
        Assert.True(string.IsNullOrWhiteSpace(upgraded));
    }

    [Fact]
    public void VerifyAndMaybeUpgrade_ReturnsFalse_OnEmptyStoredHash()
    {
        var ok = PasswordHasher.VerifyAndMaybeUpgrade("", "secret", out var upgraded);
        Assert.False(ok);
        Assert.True(string.IsNullOrWhiteSpace(upgraded));
    }
}
