using Faemiyah.BtDamageResolver.Api.ClientInterface.Compression;

namespace Faemiyah.BtDamageResolver.Api.Constants;

/// <summary>
/// Common configuration constants for Orleans usage.
/// </summary>
public static class Settings
{
    /// <summary>
    /// The compression algorithm for on-wire Redis pub/sub payloads. Server and client must agree.
    /// </summary>
    public static readonly CompressionProvider CompressionProvider = CompressionProvider.Brotli;

    /// <summary>
    /// The compression quality (0-11) for on-wire Redis pub/sub payloads. Higher = better ratio but more CPU.
    /// </summary>
    public static readonly int CompressionQuality = 4;

    /// <summary>
    /// The name of the connection string for the Redis communication bus.
    /// </summary>
    public const string RedisConnectionStringName = "Redis";

    /// <summary>
    /// The name of the connection string for the Postgres database (Orleans clustering and grain storage).
    /// </summary>
    public const string PostgresConnectionStringName = "Postgres";

    /// <summary>
    /// The ADO.NET invariant name for the Postgres database provider.
    /// </summary>
    public const string PostgresInvariantName = "Npgsql";

    /// <summary>
    /// Maximum age of game entries in hours.
    /// </summary>
    public const int MaximumGameEntryAgeHours = 24;
}