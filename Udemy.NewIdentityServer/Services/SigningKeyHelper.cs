using System.Security.Cryptography;
using Microsoft.Data.SqlClient;
using Microsoft.IdentityModel.Tokens;

namespace Udemy.NewIdentityServer.Services;

public static class SigningKeyHelper
{
    public static RsaSecurityKey GetOrCreateRsaSigningKey(string connectionString)
    {
        EnsureDatabaseExists(connectionString);

        using var conn = new SqlConnection(connectionString);
        conn.Open();

        using (var createCmd = conn.CreateCommand())
        {
            createCmd.CommandText = """
                IF OBJECT_ID('dbo.SigningKeys', 'U') IS NULL
                BEGIN
                    CREATE TABLE dbo.SigningKeys (
                        Id INT PRIMARY KEY,
                        PrivateKeyPem NVARCHAR(MAX) NOT NULL,
                        KeyId NVARCHAR(64) NOT NULL,
                        CreatedAt DATETIME2 NOT NULL DEFAULT GETUTCDATE()
                    );
                END
                """;
            createCmd.ExecuteNonQuery();
        }

        var existing = ReadKey(conn);
        if (existing is not null)
        {
            return existing;
        }

        using var rsa = RSA.Create(2048);
        var pem = rsa.ExportRSAPrivateKeyPem();
        var keyId = Guid.NewGuid().ToString("N")[..16];

        try
        {
            using var insertCmd = conn.CreateCommand();
            insertCmd.CommandText = """
                INSERT INTO dbo.SigningKeys (Id, PrivateKeyPem, KeyId)
                VALUES (1, @pem, @keyId);
                """;
            insertCmd.Parameters.AddWithValue("@pem", pem);
            insertCmd.Parameters.AddWithValue("@keyId", keyId);
            insertCmd.ExecuteNonQuery();

            var createdRsa = RSA.Create();
            createdRsa.ImportFromPem(pem);
            return new RsaSecurityKey(createdRsa) { KeyId = keyId };
        }
        catch (SqlException)
        {
            // Baska bir pod ayni anda ilk anahtari olusturduysa DB'den oku
            return ReadKey(conn) ?? throw new InvalidOperationException("SigningKey could not be loaded from SQL Server.");
        }
    }

    private static void EnsureDatabaseExists(string connectionString)
    {
        var builder = new SqlConnectionStringBuilder(connectionString);
        var dbName = builder.InitialCatalog;
        if (string.IsNullOrWhiteSpace(dbName) ||
            string.Equals(dbName, "master", StringComparison.OrdinalIgnoreCase))
        {
            return;
        }

        builder.InitialCatalog = "master";
        using var masterConn = new SqlConnection(builder.ConnectionString);
        masterConn.Open();

        using var cmd = masterConn.CreateCommand();
        cmd.CommandText = """
            IF DB_ID(@dbName) IS NULL
            BEGIN
                DECLARE @sql NVARCHAR(MAX) = N'CREATE DATABASE ' + QUOTENAME(@dbName);
                EXEC sp_executesql @sql;
            END
            """;
        cmd.Parameters.AddWithValue("@dbName", dbName);
        cmd.ExecuteNonQuery();
    }

    private static RsaSecurityKey? ReadKey(SqlConnection conn)
    {
        using var selectCmd = conn.CreateCommand();
        selectCmd.CommandText = "SELECT PrivateKeyPem, KeyId FROM dbo.SigningKeys WHERE Id = 1;";
        using var reader = selectCmd.ExecuteReader();
        if (!reader.Read())
        {
            return null;
        }

        var pem = reader.GetString(0);
        var keyId = reader.GetString(1);
        var rsa = RSA.Create();
        rsa.ImportFromPem(pem);
        return new RsaSecurityKey(rsa) { KeyId = keyId };
    }
}
