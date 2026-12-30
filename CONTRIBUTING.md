# Contributing

Contributions to UpdateVersionInfo are welcome. Keep pull requests focused and include documentation updates when changing CLI behavior.

## Prerequisites

- .NET 11 SDK.
- Git and a working copy of the repository.

## Build and package

Run these commands from the repository root:

```sh
dotnet restore UpdateVersionInfo.sln
dotnet build UpdateVersionInfo.sln -c Release
dotnet pack UpdateVersionInfo/UpdateVersionInfo.csproj -c Release -o artifacts
```

The packaged CLI is a framework-dependent .NET tool. It requires the .NET 11 runtime when installed and run.

## Verify changes

Before submitting a pull request:

1. Build the solution with the commands above.
2. For scanner or file-processor changes, create disposable fixtures for each affected file format. Run `updateversioninfo --json --dry-run -s` first and verify that the fixture files are unchanged.
3. Run the actual update against disposable copies and verify all resulting version values and timestamps.
4. For validation or CLI changes, verify the JSON result shape and process exit codes for both valid and invalid inputs.
5. Update the README and changelog when user-visible behavior changes.

Do not test update commands against valuable project files without a backup. Preview mode is intended to show the planned changes and does not write files.

## Pull requests

Use a descriptive title and explain the user-visible change, how it was verified, and any behavior or compatibility considerations. Avoid bundling unrelated formatting or cleanup changes. Do not include generated build output, local publish artifacts, or user-specific settings.
