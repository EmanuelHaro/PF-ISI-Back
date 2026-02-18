namespace InfoTrack.Presentacion.Tests;

internal static class TestCredentials
{
    // Centralized test-only credentials. Can be overridden in CI/local via env vars.
    public static string AdminUser =>
        Environment.GetEnvironmentVariable("IT_TEST_ADMIN_USER") ?? "admin";

    public static string AdminPassword =>
        Environment.GetEnvironmentVariable("IT_TEST_ADMIN_PASSWORD") ?? "it-admin-password";

    public static string SqlSaPassword =>
        Environment.GetEnvironmentVariable("IT_TEST_SA_PASSWORD") ?? "Test_SA_Strong_123!";

    public static string JwtSecretKey =>
        Environment.GetEnvironmentVariable("IT_TEST_JWT_KEY") ?? "integration-tests-only-jwt-key-min-32";
}
