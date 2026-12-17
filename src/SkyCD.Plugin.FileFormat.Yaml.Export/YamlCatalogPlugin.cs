using SkyCD.SDK.Services;
using SkyCD.Plugin.FileFormat.Yaml.Export.Export;
using SkyCD.Plugin.FileFormat.Yaml.Export.Models;
using SkyCD.SDK.Capabilities.Catalog;
using SkyCD.SDK.Capabilities.FileFormats;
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

public sealed class YamlCatalogPlugin : IFileExporter
{
    public FileFormatDescriptor SupportedFormat =>
        new(
            FormatId: "skycd-yaml",
            DisplayName: "SkyCD YAML catalog export",
            Extensions: [".yaml", ".yml"],
            MimeTypes: ["application/yaml", "text/yaml"],
            CanRead: false,
            CanWrite: true);

    public async Task<IReadOnlyList<FileFormatDataLossItem>> AssessDataLossAsync(string fileName,
        ICatalogReadRepository catalog,
        CancellationToken cancellationToken = default)
    {
        var records = catalog.ReadDocumentsAsync(cancellationToken);
        var entries = await records.Select(static record => new FileFormatDataLossEntry(record.Id, record.ParentId,
                record.Name, record.Kind.ToString(), record.Size, record.Status,
                record.Properties.ToDictionary(static pair => pair.Key, static _ => (string?)null)))
            .ToArrayAsync(cancellationToken);
        var request = new FileFormatDataLossRequest(SupportedFormat.FormatId, fileName, entries, [], "en");
        var items = FileFormatDataLossAssessmentBuilder.AssessEntries(request,
            FileFormatEntryFieldSupport.Id | FileFormatEntryFieldSupport.ParentId |
            FileFormatEntryFieldSupport.Kind | FileFormatEntryFieldSupport.Size);
        return items;
    }

    public async Task<long> WriteAsync(string destinationPath, ICatalogReadRepository catalog,
        IReadOnlyDictionary<string, object?>? metadata = null, CancellationToken cancellationToken = default)
    {
        var records = catalog.ReadDocumentsAsync(cancellationToken);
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
