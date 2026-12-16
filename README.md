[![License](https://img.shields.io/github/license/SkyCD/SkyCD.Plugin.FileFormat.Yaml.Export?style=flat-square)](LICENSE)
[![Latest release](https://img.shields.io/github/v/release/SkyCD/SkyCD.Plugin.FileFormat.Yaml.Export?style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.FileFormat.Yaml.Export/releases)
[![Build status](https://img.shields.io/github/actions/workflow/status/SkyCD/SkyCD.Plugin.FileFormat.Yaml.Export/plugin-tests.yml?branch=main&style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.FileFormat.Yaml.Export/actions/workflows/plugin-tests.yml?branch=main)
[![Downloads](https://img.shields.io/github/downloads/SkyCD/SkyCD.Plugin.FileFormat.Yaml.Export/total?style=flat-square)](https://github.com/SkyCD/SkyCD.Plugin.FileFormat.Yaml.Export/releases)
[![SkyCD v3.0+](https://img.shields.io/badge/SkyCD-v3.0%2B-blue?style=flat-square)](https://github.com/SkyCD/SkyCD/releases)

# YAML Catalog Export

This plugin adds a YAML export format that saves your SkyCD catalog as a YAML file. YAML is a plain-text format that uses indentation to show structure, so the exported file stays readable in any text editor and many programs can parse it. You get a portable copy of your catalog that you can archive, share, or process with scripts. The plugin only exports: SkyCD does not open YAML catalogs through it.

## Installation

### From the SkyCD marketplace (recommended)

1. Open SkyCD and go to **Options → Plugins**.
2. Search for "YAML Catalog Export" in the marketplace and choose **Install**.
3. SkyCD activates the plugin; restart is not required.

### Manual installation

1. Download the latest `SkyCD.Plugin.FileFormat.Yaml.Export.<version>.nupkg` from the [releases page](https://github.com/SkyCD/SkyCD.Plugin.FileFormat.Yaml.Export/releases).
2. A `.nupkg` file is a ZIP archive: extract it and copy the plugin files into a new folder under your SkyCD plugin folder (set under **Options → Plugins → Plugin folder**).
3. In **Options → Plugins**, rescan the plugin folder if SkyCD does not pick the plugin up.

## Usage

1. Open SkyCD and load a catalog.
2. Choose **File → Export...**.
3. In the save dialog, pick the **SkyCD YAML catalog export** format and choose a location, for example `my-collection.yaml`. SkyCD writes every entry of the open catalog to the file.

## What the export contains

The file has two top-level keys:

- `schemaVersion`: the document format marker, `skycd.catalog.v1`.
- `payload`: a list with one row per catalog entry. An empty catalog exports as `payload: []`.

Each row carries six fields:

- `contentsState`: the contents state of the entry (`Known`, `NotScanned` or `Incomplete`).
- `kind`: the entry kind in lowercase (`folder`, `file`, `media`, `networkfolder` or `networkresource`).
- `name`: the entry name.
- `nodeId`: the entry identifier.
- `parentId`: the identifier of the parent entry, empty for top-level entries. The parent references preserve the catalog hierarchy.
- `sizeBytes`: the entry size, written as text.

Rows are ordered by `nodeId`. Names and other text values are written as plain YAML strings: values that a YAML reader could misread as something else, such as the word `null` or a merge key, are quoted, and values that contain line breaks are double-quoted so multi-line text stays intact.

Not supported:

- Importing YAML catalogs. The format is export-only.
- Paths, statuses, descriptions and user-defined properties are not written; only the six fields above appear in the file.
- There are no export options or settings; the format is fixed.

## Contributing

- Report bugs and request features through [GitHub Issues](https://github.com/SkyCD/SkyCD.Plugin.FileFormat.Yaml.Export/issues).
- To add a feature or fix a bug, fork the repository and open a pull request against `main`.
- Development setup: the current .NET SDK and access to the SkyCD GitHub Packages feed. This repository builds from published packages only, so no SkyCD host checkout is needed.
- Build and test:
  ```sh
  dotnet build src/SkyCD.Plugin.FileFormat.Yaml.Export/SkyCD.Plugin.FileFormat.Yaml.Export.csproj -c Release
  dotnet test tests/SkyCD.Plugin.FileFormat.Yaml.Export.Tests/SkyCD.Plugin.FileFormat.Yaml.Export.Tests.csproj -c Release
  ```
- For host integration tests, check out [SkyCD](https://github.com/SkyCD/SkyCD) beside this repository and run `tools/scripts/ci/test-standalone-plugin.ps1` from that checkout.

The plugin is licensed under the MIT license; see [LICENSE](LICENSE).