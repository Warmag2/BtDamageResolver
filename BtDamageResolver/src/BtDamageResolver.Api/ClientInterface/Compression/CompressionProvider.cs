namespace Faemiyah.BtDamageResolver.Api.ClientInterface.Compression;

/// <summary>
/// Compression algorithms supported for on-wire Redis pub/sub payloads.
/// </summary>
public enum CompressionProvider
{
    /// <summary>
    /// Brotli via <c>System.IO.Compression</c>.
    /// </summary>
    Brotli,
}
