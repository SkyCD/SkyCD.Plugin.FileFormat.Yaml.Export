using System.Collections.Generic;

namespace SkyCD.Plugin.FileFormat.Yaml.Export.Models;

internal sealed record CatalogExportDocument(string SchemaVersion, IReadOnlyList<CatalogExportRow> Payload);
