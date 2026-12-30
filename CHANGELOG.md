# Changelog

## 2.1.110

- Added preflight validation for supported version files and clearer errors for malformed manifests and project files.
- Added safe preview mode (`-sim` / `--dry-run`), preflight-before-write behavior, and rollback attempts when an update fails.
- Added JSON output (`--json`) and documented process exit codes for CI use.
- Packaged the CLI as the cross-platform .NET tool `UpdateVersionInfo.Tool` and refreshed the command-line documentation.

## 2.1.108

- Renamed the .NET 11 CLI project from `UpdateVersionInfoMaui` to `UpdateVersionInfo`.