using CommandLine;

namespace Faemiyah.BtDamageResolver.DataImporter;

/// <summary>
/// Data importing options.
/// </summary>
[Verb("import")]
internal sealed class DataImportOptions
{
    /// <summary>
    /// The folder to process.
    /// </summary>
    [Option('f', "folder", Required = false, HelpText = "Folder to load data from.", Default = "./data/")]
    public string Folder { get; set; }

    /// <summary>
    /// Import or not. If set, will produce a dry-run.
    /// </summary>
    [Option('d', "dry-run", Required = false, HelpText = "If set, will only print the deserialized data and not import.", Default = false)]
    public bool DryRun { get; set; }

    /// <summary>
    /// File name pattern for the files to import.
    /// </summary>
    [Option('p', "pattern", Required = false, HelpText = "File name pattern (wildcards * and ? supported) for the files to import.", Default = "*.json")]
    public string Pattern { get; set; }
}