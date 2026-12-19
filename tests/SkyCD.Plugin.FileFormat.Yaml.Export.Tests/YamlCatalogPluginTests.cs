using SkyCD.Testing;
using SkyCD.SDK.Models;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using SkyCD.Plugin.FileFormat.Yaml.Export;
using SkyCD.SDK.Capabilities.FileFormats;
using SkyCD.SDK.Capabilities.Catalog;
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
        using var output = new TestOutput();
        await WriteAsync(output.Path, [new("file", name, CatalogItemKind.File)]);

        var row = Assert.Single(ParseRows(output.Path));
        Assert.Equal(name, row["name"]);
    }

    [Fact]
    public async Task WriteAsync_OrdersRowsByNodeId()
    {
        using var output = new TestOutput();
        CatalogItem[] records =
        [
            new("beta", "B.txt", CatalogItemKind.File),
            new("alpha", "A.txt", CatalogItemKind.File)
        ];
        await WriteAsync(output.Path, records);

        Assert.Equal(new[] { "alpha", "beta" }, ParseRows(output.Path).Select(row => row["nodeId"]));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task WriteAsync_PreservesDocumentSchemaAndOptionalFields(bool includeRow)
    {
        using var output = new TestOutput();
        CatalogItem[] records = includeRow
            ? [new("file", "Test.txt", CatalogItemKind.File) { Size = 42 }]
            : [];
        var length = await WriteAsync(output.Path, records);
        Assert.Equal(new FileInfo(output.Path).Length, length);
        string[] expected = includeRow
            ? ["schemaVersion: skycd.catalog.v1", "payload:", "- contentsState: Known", "  kind: file", "  name: Test.txt",
                "  nodeId: file", "  parentId: ", "  sizeBytes: \"42\""]
            : ["schemaVersion: skycd.catalog.v1", "payload: []"];

        var content = (await File.ReadAllTextAsync(output.Path)).ReplaceLineEndings("\n");
        Assert.Equal(string.Join("\n", expected) + "\n", content);
    }

    private static List<Dictionary<string, string?>> ParseRows(string path)
    {
        using var reader = File.OpenText(path);
        var yaml = new YamlStream();
        yaml.Load(reader);
        var root = Assert.IsType<YamlMappingNode>(Assert.Single(yaml.Documents).RootNode);
        var rows = Assert.IsType<YamlSequenceNode>(root.Children[new YamlScalarNode("payload")]);
        return rows.Children.Select(row => Assert.IsType<YamlMappingNode>(row).Children
            .ToDictionary(field => Assert.IsType<YamlScalarNode>(field.Key).Value!,
                field => Assert.IsType<YamlScalarNode>(field.Value).Value)).ToList();
    }
    private static Task<long> WriteAsync(string path, CatalogItem[] records) =>
        new YamlCatalogPlugin().WriteAsync(path, new InMemoryCatalogRepository(records));

    private sealed class TestOutput : IDisposable
    {
        private readonly DirectoryInfo directory = Directory.CreateTempSubdirectory("skycd-yaml-tests-");

        public string Path => System.IO.Path.Combine(directory.FullName, "output.yaml");

        public void Dispose() => directory.Delete(recursive: true);
    }

}
