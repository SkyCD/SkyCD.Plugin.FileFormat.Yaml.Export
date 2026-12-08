using YamlDotNet.Serialization;

namespace SkyCD.Plugin.FileFormat.Yaml.Export.Models;

internal sealed class CatalogExportRow
{
    [YamlMember(Order = 0)]
    public string? ContentsState { get; init; }

    [YamlMember(Order = 1)]
    public string? Kind { get; init; }

    [YamlMember(Order = 2)]
    public string? Name { get; init; }

    [YamlMember(Order = 3)]
    public string? NodeId { get; init; }

    [YamlMember(Order = 4)]
    public string? ParentId { get; init; }

    [YamlMember(Order = 5)]
    public string? SizeBytes { get; init; }
}
