# Contributing

How the packages fit together is in [.docs/ARCHITECTURE.md](.docs/ARCHITECTURE.md).

## Run the checks the way CI does

```sh
task check   # or: task check DOCKER=1
```

It runs, in this order: `dotnet format --verify-no-changes` (formatting and code style), a Release build (analyzers, public API, NuGet audit), `dotnet pack` for each package (package validation) and the tests. The commands are in `Taskfile.yaml`; CI runs them directly.

CI runs the tests on Linux (.NET 10) and Windows (.NET 10 and .NET Framework 4.8, which runs the `netstandard2.0` build). It also runs betterleaks over the git history and a Trivy secret scan. A pull request can only merge with green checks.

The host needs Task and Docker; the .NET SDK is optional for the checks but needed by an IDE. Any other tool runs in a container through a task, with its image version pinned in `Taskfile.yaml` and kept current by Renovate. `task lint` runs actionlint and shellcheck.

## Rules that are not up for negotiation

**Never weaken an analyzer setting to make an error go away.** Not `.editorconfig`, `Directory.Build.props` or a `#pragma warning disable`. Fix the code. If a rule is wrong for this codebase, change it deliberately in its own commit.

**The SDK never breaks the customer's page.** Nothing in a render path throws because of Varify. A failure (config, cache, cookie, unknown experiment) ends in the untracked original and is logged.

**`Varify` depends on no framework.** Its dependencies are limited to what every .NET app already has or can share.

**The bucketing formula and the cookie format don't change.** They are shared with varify-sdk-js and varify-sdk-php; changing either moves visitors between variations of running experiments.

**`netstandard2.0` is the floor for `Varify`.** Code there compiles for both targets; APIs only available in .NET 10 go behind `#if NET` with an equivalent for the other.

## Code style in short

- When two pieces don't fit, change the one that is wrong, usually the producer of the bad value, instead of wrapping it in an adapter, cast or guard. Prefer the fix that deletes code. Don't handle cases no current caller produces.
- Nullable reference types are on. Input from outside the SDK (the config file, cookies, query parameters) stays a `string` until a parser has turned it into typed objects.
- `sealed` classes, `readonly` where possible. Types are `internal` unless they are public API.
- Public API changes are breaking changes for customers. Add rather than rename. `PublicAPI.Unshipped.txt` lists what is new since the last release; the build fails until a public change is recorded there.
- No comments that say what the code does. A comment is for: security reasoning, framework behaviour, or an invariant a reader would otherwise "fix" away. XML doc comments on public API are required and are what customers see in their IDE. Never mention callers, sibling files or ordering.

## Tests

xUnit v3 on Microsoft.Testing.Platform, in `tests/`, one test class per class under test. Test names state the behaviour (`Assignment_StaysSticky_WhenTheSplitChanges`), and each test reads Arrange, Act, Assert, separated by one blank line.

For anything that renders or sets cookies, check it in the example app as well: `task example`.

## Releases

Every push to `main` runs `scripts/release.sh` once the checks pass. Each package has its own version:

- A package is released when files in its folder changed since its last tag (`Varify@0.1.0`). `chore`/`test`/`style` commits don't count.
- The commit types decide the bump: `fix` a patch, `feat` a minor. Below 1.0 a breaking change bumps the minor.
- The script writes the version into the package's `.csproj`, git-cliff (`cliff.toml`) writes its `CHANGELOG.md`, the job commits both as `chore(release): publish [skip ci]`, tags it, creates a GitHub release and packs the package.
- The `publish` job then waits for a maintainer to approve the `nuget` environment and pushes the packages to nuget.org through Trusted Publishing.

`DRY_RUN=1 scripts/release.sh` in a scratch clone commits, tags and packs locally and prints what it would push. It needs git-cliff and jq.

### Releasing

A repository admin releases once `develop` is green, then brings the release commit back:

```sh
git push origin develop:main
# after the release job:
git fetch origin && git push origin origin/main:develop
```

Neither direction goes through a pull request: GitHub's rebase merge recreates the commits with new SHAs, and `main` and `develop` would no longer fast-forward into each other. `main` takes only fast-forwards of commits whose checks passed. If something was merged into `develop` while the job ran, the push back is rejected; rebase those commits onto `main` and force-push `develop`.

## Branches

Work on a branch off `develop` and finish it through a pull request into `develop`. `main` is the release branch and only moves as described under [Releasing](#releasing). Never merge into `develop` or `main` locally.

## Commits

Conventional commits. Allowed types: `build`, `chore`, `docs`, `feat`, `fix`, `perf`, `refactor`, `release`, `style`, `test`, `update`. Body lines can be at most 100 characters.

Write the message as the change, nothing else: no tool attribution, no generated-by footers. The body, when there is one, explains _why_; the diff already shows what changed. The same goes for pull request descriptions.

## Dependencies

Renovate opens pull requests into `develop` every two hours, run from [varify-io/renovate](https://github.com/varify-io/renovate); the Dependency Dashboard issue lists what is pending, and majors wait there for approval. New releases wait 5 days. All versions live in `Directory.Packages.props`. A version there is the minimum a customer's app must resolve, so for dependencies of the published packages, keep it as low as the code allows.
