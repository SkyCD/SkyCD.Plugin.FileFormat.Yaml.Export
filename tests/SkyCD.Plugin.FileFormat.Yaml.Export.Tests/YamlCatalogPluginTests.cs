using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using SkyCD.Plugin.FileFormat.Yaml.Export;
using SkyCD.SDK.Capabilities.FileFormats;
using Xunit;
using YamlDotNet.RepresentationModel;

namespace SkyCD.Plugin.FileFormat.Yaml.Export.Tests;

public class YamlCatalogPluginTests
{
    [Fact]
    public void SupportedFormat_ExposesYamlExtensions()
    {
        var format = new YamlCatalogPlugin().SupportedFormat;

        Assert.Equal("skycd-yaml", format.FormatId);
        Assert.Contains(".yaml", format.Extensions);
        Assert.Contains(".yml", format.Extensions);
        Assert.False(format.CanRead);
        Assert.True(format.CanWrite);
    }

    [Theory]
    [InlineData("null")]
    [InlineData("Null")]
    [InlineData("NULL")]
    [InlineData("~")]
    [InlineData("notes*archive.txt")]
    [InlineData("prefix <<: suffix")]
    [InlineData("<<")]
    [InlineData("line\rline")]
    [InlineData("line\nline")]
    [InlineData("line\r\nline")]
    [InlineData("line\u0085line")]
    [InlineData("line\u2028line")]
    [InlineData("line\u2029line")]
    public async Task WriteAsync_PreservesNamesAsYamlStrings(string name)
    {
        await using var target = new MemoryStream();
        var result = await new YamlCatalogPlugin().WriteAsync(new FileFormatWriteRequest
        {
            FormatId = "skycd-yaml",
            Target = target,
            Payload = new List<Dictionary<string, object?>>
            {
                new() { ["nodeId"] = "file", ["kind"] = "file", ["name"] = name }
            }
        });

        Assert.True(result.Success, result.Error);
        target.Position = 0;
        var row = Assert.Single(ParseRows(target));
        Assert.Equal(name, row["name"]);
    }

    [Theory]
    [InlineData(false, "alpha", "beta")]
    [InlineData(true, "beta", "alpha")]
    public async Task WriteAsync_OrdersRowsByNodeIdUnlessInputOrderIsPreserved(
        bool preserveInputOrder, string firstNodeId, string secondNodeId)
    {
        await using var target = new MemoryStream();
        var result = await new YamlCatalogPlugin().WriteAsync(new FileFormatWriteRequest
        {
            FormatId = "skycd-yaml",
            Target = target,
            Payload = new List<Dictionary<string, object?>>
            {
                new() { ["nodeId"] = "beta", ["kind"] = "file", ["name"] = "B.txt" },
                new() { ["nodeId"] = "alpha", ["kind"] = "file", ["name"] = "A.txt" }
            },
            PreserveInputOrder = preserveInputOrder
        });

        Assert.True(result.Success, result.Error);
        target.Position = 0;
        Assert.Equal(new[] { firstNodeId, secondNodeId }, ParseRows(target).Select(row => row["nodeId"]));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task WriteAsync_PreservesDocumentSchemaAndOptionalFields(bool includeRow)
    {
        var rows = new List<Dictionary<string, object?>>();
        if (includeRow)
        {
            rows.Add(new() { ["nodeId"] = "file", ["sizeBytes"] = 42, ["parentId"] = null });
        }

        await using var target = new MemoryStream();
        var result = await new YamlCatalogPlugin().WriteAsync(new FileFormatWriteRequest
        {
            FormatId = "skycd-yaml",
            Target = target,
            Payload = rows
        });

        Assert.True(result.Success, result.Error);
        string[] expected = includeRow
            ? ["schemaVersion: skycd.catalog.v1", "payload:", "- contentsState: ", "  kind: ", "  name: ",
                "  nodeId: file", "  parentId: ", "  sizeBytes: \"42\""]
            : ["schemaVersion: skycd.catalog.v1", "payload: []"];

        var content = System.Text.Encoding.UTF8.GetString(target.ToArray()).ReplaceLineEndings("\n");
        Assert.Equal(string.Join("\n", expected) + "\n", content);
    }

    private static List<Dictionary<string, string?>> ParseRows(Stream output)
    {
        using var reader = new StreamReader(output);
        var yaml = new YamlStream();
        yaml.Load(reader);
        var root = Assert.IsType<YamlMappingNode>(Assert.Single(yaml.Documents).RootNode);
        var rows = Assert.IsType<YamlSequenceNode>(root.Children[new YamlScalarNode("payload")]);
        return rows.Children.Select(row => Assert.IsType<YamlMappingNode>(row).Children
            .ToDictionary(field => Assert.IsType<YamlScalarNode>(field.Key).Value!,
                field => Assert.IsType<YamlScalarNode>(field.Value).Value)).ToList();
    }
}
