# UpdateVersionInfo

UpdateVersionInfo is a .NET 11 command-line tool that scans project files and keeps application version metadata synchronized. It can run as a framework-dependent .NET tool on operating systems supported by .NET 11, or be published as a self-contained executable for a specific runtime.

The scanner starts in the current working directory. By default it scans that directory only; pass `-s` to include subdirectories. Run a preview before applying changes, especially when scanning a large solution.

## Supported files

| File | What is read or updated |
|---|---|
| `VersionInfo.cs` | Master version marker (`//# <version>`) and generated version/build information. |
| `AndroidManifest.xml` | Android `versionName` and `versionCode`. |
| `Info.plist` | iOS `CFBundleVersion` and `CFBundleShortVersionString`. Framework plist files are skipped. |
| `Package.appxmanifest` | UWP/Windows package `Identity` version. |
| Packable/versioned `.csproj` | `AssemblyVersion`, `FileVersion`, and `Version` properties. |
| `LastUpdate.json` | Release version and build timestamp in the UpdateVersionInfo release-details format. |

Malformed or unsupported files with recognized version-file names are reported during preflight. A project file is considered a NuGet/version project when it declares `IsPackable=true`, a version property, or `PackageVersion`.

## Version selection

When exactly one `VersionInfo.cs` is found, its version is the master version: UpdateVersionInfo calculates one next version and applies it to all discovered supported files. If there is no master file, the next version is calculated from each file's current version. Three-part versions increment the build component; four-part versions increment the revision component. `-tso` updates timestamps without incrementing the version.

More than one `VersionInfo.cs` is ambiguous and stops the operation. `VersionInfo.cs` is generated from `UpdateVersionInfo/Template/VersionInfo.txt`; use `-gvi` to generate it and avoid hand-editing generated content.



## Command-line options

Run `updateversioninfo -?` to display help.

| Option | Description |
|---|---|
| `-?` | Show help. |
| `-sim`, `--dry-run` | Validate and preview the planned changes without writing files. |
| `--json` | Emit a machine-readable JSON result to standard output. |
| `-i` | Read and display current versions without updating files. |
| `-s` | Scan subdirectories recursively. |
| `-tso` | Update build timestamps without incrementing versions. |
| `-gvi` | Generate `VersionInfo.cs` in the current directory. |
| `-ui` | Generate `VersionInfo.cs` implementing `IVersionInfo`. |
| `-nr` | Legacy option accepted by the CLI; it currently does not change version-increment behavior. |

The older `-v=auto` and `-p=scan` examples are not supported by this CLI. It selects files by scanning the current working directory rather than taking explicit file paths.

## CI and automation

Add `--json` to get one JSON document with this shape:

```json
{
  "success": true,
  "message": "Preview complete; no files were changed.",
  "files": [
    {
      "file": "src/VersionInfo.cs",
      "processor": "VInfo",
      "previousVersion": "1.2.3",
      "newVersion": "1.2.4",
      "status": "preview"
    }
  ]
}
```

File statuses include `info`, `preview`, `updated`, `invalid`, and `failed`. The optional `error` field is present when a file has an error.

| Exit code | Meaning |
|---:|---|
| `0` | Help, version scan, preview, or update succeeded. |
| `1` | Scan, file validation, or update failed; no supported files were found; or generation failed. |
| `2` | An unsupported argument was supplied or multiple master `VersionInfo.cs` files were found. |

Every candidate is validated before any file is changed. If an update fails after writes begin, the tool attempts to restore all attempted files from their original contents. Rollback failures are included in the error message; keep backups when updating important files.

## Build and install

Prerequisite: the .NET 11 SDK to build or pack the tool, and the .NET 11 runtime to run the framework-dependent tool.

From the repository root:

```sh
dotnet build UpdateVersionInfo.sln -c Release
dotnet pack UpdateVersionInfo/UpdateVersionInfo.csproj -c Release -o artifacts
dotnet tool install --global UpdateVersionInfo.Tool --add-source artifacts
```

Run the tool from the solution or project directory you intend to scan:

```sh
updateversioninfo --json --dry-run -s
updateversioninfo --json -s
updateversioninfo -i -s
```

The first command previews a recursive update; the second applies it; the third reports versions without changing files. Run the preview first and check the working directory before applying an update.

To publish self-contained single-file binaries for the Windows and macOS architectures configured by the repository, run `UpdateVersionInfo/x2.bat` on Windows.