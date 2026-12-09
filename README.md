# varify-sdk-dotnet

.NET SDKs for running Varify experiments on the server: the visitor is assigned while the app renders the page, instead of in varify.js on the page.

| Package                                         | What it is                                                                                      |
| ----------------------------------------------- | ----------------------------------------------------------------------------------------------- |
| [`Varify`](src/Varify)                          | Framework-agnostic: loads the delivery file, buckets visitors locally, keeps assignments sticky |
| [`Varify.AspNetCore`](src/Varify.AspNetCore)    | ASP.NET Core: middleware, dependency injection, Razor tag helpers                                |

Both are published to nuget.org. [`examples/AspNetCoreApp`](examples/AspNetCoreApp) uses them in a Razor Pages app. The package READMEs are the user documentation.

The JavaScript and PHP counterparts are varify-sdk-js and varify-sdk-php; all SDKs must assign a visitor identically.

## Setup

Needs [Task](https://taskfile.dev) and Docker. With the .NET SDK named in `global.json` (10.0.202 or a later 10.0 feature band) installed, tasks use it; without it, they run in the SDK container from `compose.yaml`. `DOCKER=1` forces the container. Your IDE needs the local SDK.

```sh
task check            # with the local SDK
task check DOCKER=1   # in the container
```

The container keeps its build output and NuGet cache in Docker volumes, so it doesn't clash with a host build.

## Commands

| Command             | Does                                                                                 |
| ------------------- | ------------------------------------------------------------------------------------ |
| `task check`        | What CI runs: format check, build, pack, tests                                       |
| `task build`        | Builds everything; analyzers, code style and the public API check fail it            |
| `task test`         | xUnit v3 on .NET 10; `task test -- --project tests/Varify.Tests --filter-class '*X'` narrows it |
| `task format`       | Fixes formatting and code style; `task format:check` only checks                     |
| `task pack`         | Builds the packages into `artifacts/package/` and validates them                     |
| `task lint`         | actionlint and shellcheck, in Docker                                                 |
| `task example`      | The example app                                                                      |

`task` lists them all.

## Example app

```sh
task example   # http://localhost:3200
```

## Contributing

Branches, commits, releases and code rules: [CONTRIBUTING.md](CONTRIBUTING.md). How a request flows through the SDK: [.docs/ARCHITECTURE.md](.docs/ARCHITECTURE.md).
