using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading.Tasks;
using Faemiyah.BtDamageResolver.Api.ClientInterface.Repositories.Providers;
using Faemiyah.BtDamageResolver.Api.Entities.Interfaces;
using Faemiyah.BtDamageResolver.Api.Entities.RepositoryEntities;
using Microsoft.Extensions.Logging;

namespace Faemiyah.BtDamageResolver.DataExporter;

/// <summary>
/// The data exporter.
/// </summary>
internal sealed class DataExporter
{
    private readonly ILogger<DataExporter> _logger;
    private readonly JsonSerializerOptions _jsonSerializerOptions;
    private readonly RepositoryProvider _repositoryProvider;

    /// <summary>
    /// Initializes a new instance of the <see cref="DataExporter"/> class.
    /// </summary>
    /// <param name="logger">The logger.</param>
    /// <param name="repositoryProvider">The repository provider.</param>
    public DataExporter(ILogger<DataExporter> logger, RepositoryProvider repositoryProvider)
    {
        _logger = logger;
        _repositoryProvider = repositoryProvider;
        _jsonSerializerOptions = Faemiyah.Common.JsonConfiguration.CreateJsonSerializerOptions();

        // Pretty printing options
        _jsonSerializerOptions.IndentCharacter = ' ';
        _jsonSerializerOptions.IndentSize = 4;
        _jsonSerializerOptions.WriteIndented = true;
    }

    /// <summary>
    /// Exports data from resolver database.
    /// </summary>
    /// <remarks>
    /// Only units for now.
    /// </remarks>
    /// <param name="options">Data exporting options.</param>
    /// <returns>A task which finishes when data exporting is completed.</returns>
    public async Task Work(DataExportOptions options)
    {
        var data = FetchData();
        _logger.LogInformation("{Count} data objects matched the filter(s)", data.Count);

        foreach (var dataObject in data)
        {
            _logger.LogInformation("{Object}", JsonSerializer.Serialize(dataObject, _jsonSerializerOptions));
        }

        if (!options.DryRun)
        {
            if (!Directory.Exists(options.Folder))
            {
                throw new FileNotFoundException($"{options.Folder} is not a valid directory.");
            }

            foreach (var dataObject in data)
            {
                var dataName = (dataObject as IEntity<string>)?.GetName();

                _logger.LogInformation("Exporting Entity {Type} {Name}", dataObject.GetType(), dataName);

                switch (dataObject)
                {
                    case Unit unit:
                        var filename = Path.Combine(options.Folder, $"Unit_{unit.Type}_{dataName}.json".Replace(' ', '_'));
                        await File.WriteAllTextAsync(filename, JsonSerializer.Serialize(dataObject, _jsonSerializerOptions));
                        break;
                    default:
                        throw new InvalidOperationException($"Exporting of objects of type {dataObject.GetType()} is not supported.");
                }
            }
        }

        _logger.LogInformation("Finished exporting.");
    }

    private List<object> FetchData()
    {
        var exportedDataObjects = new List<object>();

        exportedDataObjects.AddRange(_repositoryProvider.UnitRepository.GetAll());

        return exportedDataObjects;
    }
}
