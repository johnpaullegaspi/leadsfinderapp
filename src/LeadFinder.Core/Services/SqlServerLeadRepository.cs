using LeadFinder.Core.Configuration;
using LeadFinder.Core.Exceptions;
using LeadFinder.Core.Models;
using Microsoft.Data.SqlClient;

namespace LeadFinder.Core.Services;

/// <summary>
/// Persists leads to a local SQL Server database. The Leads table is created automatically
/// (matching sql/CreateDatabase.sql) if it doesn't already exist, so "Save to DB" works even if
/// the setup script was never run manually. Email de-duplication relies on the server's default
/// (case-insensitive) collation, matched by the in-memory checks here.
/// </summary>
public sealed class SqlServerLeadRepository : ILeadRepository
{
    /// <summary>Builds a connection string from saved settings and (if using SQL auth) a password.</summary>
    public static string BuildConnectionString(AppSettings settings, string? password)
    {
        var builder = new SqlConnectionStringBuilder
        {
            DataSource = settings.DbServer,
            InitialCatalog = settings.DbDatabase,
            TrustServerCertificate = true, // local/dev SQL Server instances typically use a self-signed cert
            ConnectTimeout = 15,
        };

        if (settings.DbUseWindowsAuth)
        {
            builder.IntegratedSecurity = true;
        }
        else
        {
            builder.UserID = settings.DbUsername;
            builder.Password = password ?? string.Empty;
        }

        return builder.ConnectionString;
    }

    public async Task TestConnectionAsync(string connectionString, CancellationToken cancellationToken)
    {
        try
        {
            await using var connection = new SqlConnection(connectionString);
            await connection.OpenAsync(cancellationToken);
        }
        catch (SqlException ex)
        {
            throw new LeadFinderException($"Could not connect to SQL Server: {ex.Message}", ex);
        }
        catch (InvalidOperationException ex)
        {
            throw new LeadFinderException($"Invalid connection details: {ex.Message}", ex);
        }
    }

    public async Task<DbSaveResult> SaveNewLeadsAsync(IReadOnlyList<Lead> leads, string connectionString, CancellationToken cancellationToken)
    {
        var candidates = new List<Lead>();
        var seenInBatch = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var skippedNoEmail = 0;
        var skippedDuplicate = 0;

        foreach (var lead in leads)
        {
            var email = lead.Email.Trim();
            if (email.Length == 0)
            {
                skippedNoEmail++;
                continue;
            }
            if (!seenInBatch.Add(email))
            {
                skippedDuplicate++;
                continue;
            }
            candidates.Add(lead);
        }

        if (candidates.Count == 0)
        {
            return new DbSaveResult(0, skippedDuplicate, skippedNoEmail);
        }

        try
        {
            await using var connection = new SqlConnection(connectionString);
            await connection.OpenAsync(cancellationToken);

            await EnsureTableExistsAsync(connection, cancellationToken);

            var existingEmails = await GetExistingEmailsAsync(connection, candidates.Select(l => l.Email.Trim()), cancellationToken);

            var inserted = 0;

            var transaction = (SqlTransaction)await connection.BeginTransactionAsync(cancellationToken);
            await using (transaction)
            {
                try
                {
                    foreach (var lead in candidates)
                    {
                        var email = lead.Email.Trim();
                        if (!existingEmails.Add(email))
                        {
                            // Already in the DB (or just inserted earlier in this same loop).
                            skippedDuplicate++;
                            continue;
                        }

                        await InsertLeadAsync(connection, transaction, lead, cancellationToken);
                        inserted++;
                    }

                    await transaction.CommitAsync(cancellationToken);
                }
                catch
                {
                    await transaction.RollbackAsync(cancellationToken);
                    throw;
                }
            }

            return new DbSaveResult(inserted, skippedDuplicate, skippedNoEmail);
        }
        catch (SqlException ex)
        {
            throw new LeadFinderException($"Could not save to the database: {ex.Message}", ex);
        }
    }

    private static async Task EnsureTableExistsAsync(SqlConnection connection, CancellationToken cancellationToken)
    {
        const string sql = """
            IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Leads' AND schema_id = SCHEMA_ID('dbo'))
            BEGIN
                CREATE TABLE dbo.Leads
                (
                    Id              INT IDENTITY(1,1) NOT NULL PRIMARY KEY,
                    CreatedDate     DATETIME2          NOT NULL CONSTRAINT DF_Leads_CreatedDate DEFAULT (SYSDATETIME()),
                    BusinessName    NVARCHAR(300)      NOT NULL,
                    Category        NVARCHAR(200)      NULL,
                    Address         NVARCHAR(500)      NULL,
                    Phone           NVARCHAR(50)        NULL,
                    Website         NVARCHAR(500)      NULL,
                    Email           NVARCHAR(320)      NOT NULL,
                    GooglePlaceId   NVARCHAR(200)       NULL,
                    Rating          FLOAT               NULL,
                    ReviewCount     INT                 NULL,
                    BusinessStatus  NVARCHAR(50)        NULL,
                    CONSTRAINT UQ_Leads_Email UNIQUE (Email)
                );
                CREATE INDEX IX_Leads_CreatedDate ON dbo.Leads (CreatedDate);
            END
            """;

        await using var command = new SqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static async Task<HashSet<string>> GetExistingEmailsAsync(
        SqlConnection connection, IEnumerable<string> candidateEmails, CancellationToken cancellationToken)
    {
        var emails = candidateEmails.Distinct(StringComparer.OrdinalIgnoreCase).ToList();
        var result = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (emails.Count == 0)
        {
            return result;
        }

        var parameterNames = emails.Select((_, i) => $"@e{i}").ToArray();
        var sql = $"SELECT Email FROM dbo.Leads WHERE Email IN ({string.Join(",", parameterNames)})";

        await using var command = new SqlCommand(sql, connection);
        for (var i = 0; i < emails.Count; i++)
        {
            command.Parameters.AddWithValue(parameterNames[i], emails[i]);
        }

        await using var reader = await command.ExecuteReaderAsync(cancellationToken);
        while (await reader.ReadAsync(cancellationToken))
        {
            result.Add(reader.GetString(0));
        }

        return result;
    }

    private static async Task InsertLeadAsync(SqlConnection connection, SqlTransaction transaction, Lead lead, CancellationToken cancellationToken)
    {
        const string sql = """
            INSERT INTO dbo.Leads
                (BusinessName, Category, Address, Phone, Website, Email, GooglePlaceId, Rating, ReviewCount, BusinessStatus)
            VALUES
                (@BusinessName, @Category, @Address, @Phone, @Website, @Email, @GooglePlaceId, @Rating, @ReviewCount, @BusinessStatus)
            """;

        await using var command = new SqlCommand(sql, connection, transaction);
        command.Parameters.AddWithValue("@BusinessName", lead.Name);
        command.Parameters.AddWithValue("@Category", lead.Category);
        command.Parameters.AddWithValue("@Address", lead.Address);
        command.Parameters.AddWithValue("@Phone", lead.Phone);
        command.Parameters.AddWithValue("@Website", lead.Website);
        command.Parameters.AddWithValue("@Email", lead.Email.Trim());
        command.Parameters.AddWithValue("@GooglePlaceId", string.IsNullOrEmpty(lead.PlaceId) ? (object)DBNull.Value : lead.PlaceId);
        command.Parameters.AddWithValue("@Rating", lead.Rating.HasValue ? (object)lead.Rating.Value : DBNull.Value);
        command.Parameters.AddWithValue("@ReviewCount", lead.ReviewCount.HasValue ? (object)lead.ReviewCount.Value : DBNull.Value);
        command.Parameters.AddWithValue("@BusinessStatus", lead.BusinessStatus);

        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
