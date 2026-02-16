using Microsoft.Data.SqlClient;

namespace InfoTrack.Infraestructura.Persistence;

public static class DatabaseBootstrap
{
    /// <summary>
    /// Ensures the SQL Server database referenced by the connection string exists.
    /// This keeps deployments KISS: only SQL Server needs to be up; the app can create its DB then run migrations.
    /// </summary>
    public static void EnsureSqlServerDatabaseExists(string? connectionString)
    {
        if (string.IsNullOrWhiteSpace(connectionString))
            return;

        var csb = new SqlConnectionStringBuilder(connectionString);
        var database = csb.InitialCatalog;
        if (string.IsNullOrWhiteSpace(database))
            return;

        // Connect to master to create the target database if missing.
        var masterCsb = new SqlConnectionStringBuilder(connectionString)
        {
            InitialCatalog = "master"
        };

        using var conn = new SqlConnection(masterCsb.ConnectionString);
        conn.Open();

        using var cmd = conn.CreateCommand();
        cmd.CommandText = @"
DECLARE @db sysname = @database;
IF DB_ID(@db) IS NULL
BEGIN
    DECLARE @sql nvarchar(max) = N'CREATE DATABASE ' + QUOTENAME(@db) + N';';
    EXEC (@sql);
END
";
        cmd.Parameters.AddWithValue("@database", database);
        cmd.ExecuteNonQuery();
    }
}

