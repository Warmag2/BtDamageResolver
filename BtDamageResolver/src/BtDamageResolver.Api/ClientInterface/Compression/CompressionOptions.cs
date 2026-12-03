using System;

namespace Faemiyah.BtDamageResolver.Api.ClientInterface.Compression;

/// <summary>
/// Defines options for on-wire compression of Redis pub/sub payloads.
/// </summary>
[Serializable]
public class CompressionOptions
{
    /// <summary>
    /// The compression algorithm to use. Server and client must agree.
    /// </summary>
    public CompressionProvider Provider { get; set; } = CompressionProvider.Brotli;

    /// <summary>
    /// The compression quality (0-11). Higher = better ratio but more CPU; 4 is a balanced default.
    /// Mapped through to <c>BrotliEncoder</c> quality.
    /// </summary>
    /// <remarks>
    /// Values outside 0-11 are clamped to the nearest end of the range.
    /// </remarks>
    public int Quality { get; set; } = 4;
}
