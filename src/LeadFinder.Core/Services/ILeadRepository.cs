using LeadFinder.Core.Models;

namespace LeadFinder.Core.Services;

/// <summary>Outcome of a "Save to DB" operation.</summary>
public readonly record struct DbSaveResult(int Inserted, int SkippedDuplicate, int SkippedNoEmail)
{
    public int TotalConsidered => Inserted + SkippedDuplicate + SkippedNoEmail;
}

/// <summary>
/// Persists leads to a SQL Server database, keeping only one row per unique email address.
/// </summary>
public interface ILeadRepository
{
    /// <summary>Opens a connection and immediately closes it, to validate connection details.</summary>
    Task TestConnectionAsync(string connectionString, CancellationToken cancellationToken);

    /// <summary>
    /// Inserts every lead that has an email address not already present in the database
    /// (case-insensitive) and not repeated within <paramref name="leads"/> itself. Leads with
    /// no email address are skipped entirely, since there is nothing to de-duplicate on.
    /// </summary>
    Task<DbSaveResult> SaveNewLeadsAsync(IReadOnlyList<Lead> leads, string connectionString, CancellationToken cancellationToken);
}
