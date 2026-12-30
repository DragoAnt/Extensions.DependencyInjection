# Contributing

Issues and pull requests are welcome. For anything larger than a small fix, open an issue first so the approach can be agreed before you write the code.

## Build and test

You need the .NET SDK pinned in [global.json](./global.json), plus the .NET 9 runtime for the tests. Then run the same steps as CI:

```sh
dotnet restore src/DragoAnt.Extensions.DependencyInjection.slnx
dotnet build src/DragoAnt.Extensions.DependencyInjection.slnx -c Release --no-restore
dotnet test --solution src/DragoAnt.Extensions.DependencyInjection.slnx -c Release --no-build
```

Tests use xUnit v3 on Microsoft.Testing.Platform v2, with FluentAssertions 7 and Verify snapshots. When a snapshot changes on purpose, review the `*.received.*` file and replace the matching `*.verified.*` file with it.

## Shared build settings

The shared MSBuild settings come from [DragoAnt.Build.Sdk.Own](https://github.com/DragoAnt/Build.Sdk.Own), an MSBuild SDK from nuget.org. `global.json` pins its version; change that line to move to another release.

Repository settings live in `src/Directory.Build.props` (target frameworks, team), `src/Directory.Version.props` (the next release's `VersionPrefix`) and `src/Directory.Packages.props` (package versions the SDK does not provide).

## Pull requests

- Branch from `main` and target `main`.
- Add or update tests for every behavior change.
- Keep the build warning-free: warnings are treated as errors.
- The `ci` workflow must pass on the pull request.

Releases are published to nuget.org by the maintainers from a GitHub release.
