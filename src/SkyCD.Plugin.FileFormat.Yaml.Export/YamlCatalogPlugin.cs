using SkyCD.SDK.FileFormats.DataLoss;

using SkyCD.SDK.Database.Catalog;
using SkyCD.Plugin.FileFormat.Yaml.Export.Export;
using SkyCD.Plugin.FileFormat.Yaml.Export.Models;

using SkyCD.SDK.FileFormats;
using SkyCD.SDK.FileFormats.Writing;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Threading;
using System;
using YamlDotNet.Serialization.NamingConventions;
using YamlDotNet.Serialization;

namespace SkyCD.Plugin.FileFormat.Yaml.Export;

public sealed class YamlCatalogPlugin : IFileExporterCapability
{
    public FileFormatDescriptor SupportedFormat =>
        new(
            FormatId: "skycd-yaml",
            DisplayName: "SkyCD YAML catalog export",
            Extensions: [".yaml", ".yml"],
            MimeTypes: ["application/yaml", "text/yaml"],
            CanRead: false,
            CanWrite: true);

    public async Task<FileFormatDataLossCollection> AssessDataLossAsync(string fileName,
        ICatalog catalog,
        CancellationToken cancellationToken = default)
    {
        var loss = new FileFormatDataLossCollection();
        loss.Add(FileFormatDataLossCategories.CatalogMetadata, catalog.Properties.Count);
        await foreach (var record in catalog.Items.GetAll(cancellationToken).WithCancellation(cancellationToken))
        {
            if (!string.IsNullOrWhiteSpace(record.Status)) loss.Add(FileFormatDataLossCategories.EntryStatuses);
            if (record.Properties.Count > 0) loss.Add(FileFormatDataLossCategories.EntryProperties, record.Properties.Count);
        }

        return loss;
    }

    public async Task<long> WriteAsync(string destinationPath, ICatalog catalog,
        CancellationToken cancellationToken = default)
    {
        var records = catalog.Items.GetAll(cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        var rows = await CatalogExportRows.PrepareAsync(records, cancellationToken);
        var document = new CatalogExportDocument("skycd.catalog.v1", rows);

        var serializer = new SerializerBuilder()
            .WithNamingConvention(CamelCaseNamingConvention.Instance)
            .WithEventEmitter(next => new LineBreakQuotingEmitter(next))
            .DisableAliases()
            .WithQuotingNecessaryStrings()
            .Build();

        var yaml = serializer.Serialize(document);
        cancellationToken.ThrowIfCancellationRequested();
        await using var target = new FileStream(destinationPath, FileMode.CreateNew, FileAccess.Write,
            FileShare.None, bufferSize: 4096, useAsync: true);
        await using var writer = new StreamWriter(target, new UTF8Encoding(false), leaveOpen: true);
        await writer.WriteAsync(yaml.AsMemory(), cancellationToken);
        await writer.FlushAsync(cancellationToken);
        return target.Length;
    }
}
