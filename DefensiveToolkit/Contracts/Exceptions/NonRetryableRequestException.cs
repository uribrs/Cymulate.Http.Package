namespace DefensiveToolkit.Contracts.Exceptions;

/// <summary>
/// Marks a failure as explicitly non-retryable, even if higher layers are configured to retry broadly.
/// </summary>
public sealed class NonRetryableRequestException : Exception
{
    public NonRetryableRequestException(string message) : base(message) { }
    public NonRetryableRequestException(string message, Exception innerException) : base(message, innerException) { }
}