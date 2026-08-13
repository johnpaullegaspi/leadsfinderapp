namespace LeadFinder.Core.Exceptions;

/// <summary>
/// A user-facing error raised by a Core service (bad API key, no results, network failure, etc.).
/// The message is safe to display directly in the UI.
/// </summary>
public sealed class LeadFinderException : Exception
{
    public LeadFinderException(string message) : base(message)
    {
    }

    public LeadFinderException(string message, Exception innerException) : base(message, innerException)
    {
    }
}
