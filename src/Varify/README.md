# Varify

The framework-agnostic core of the Varify .NET SDKs: it loads a team's experiment config, assigns visitors locally and keeps their assignments sticky in a cookie. Runs on .NET Framework 4.6.2+ and .NET (Core) 2.0+ through `netstandard2.0`, with a dedicated `net10.0` build.

ASP.NET Core apps use [`Varify.AspNetCore`](https://www.nuget.org/packages/Varify.AspNetCore) instead. Use this package directly in other .NET apps, or to build an integration for another framework.

## Requirements

- An experiment of type **server-side** in Varify
- varify.js on the page, if exposures should be tracked. The SDK hands every exposure to varify.js, which applies consent and sends it to your tracking provider.

## Install

```sh
dotnet add package Varify
```

## Usage

```csharp
using Varify;

// Once per application, shared by all requests.
var varify = new VarifyClient(new VarifyOptions { TeamId = "your-team-id" }, httpClient, logger);

// Once per request, before rendering.
var visitor = await varify.GetVisitorAsync(new VarifyRequest(
    request.Cookies["varify"],
    request.Query[VarifyRequest.ForceParameterName],
    request.Headers["User-Agent"]));

if (visitor.NeedsCookieWrite)
{
    // Write visitor.CookieValue as the `varify` cookie: httpOnly, SameSite=Lax, 400 days.
}
// Keep responses out of shared caches that write the cookie or whose page read an assignment
// (visitor.HasReadAssignments).

var assignment = visitor.GetAssignment(269);
if (assignment.Is(311))
{
    // the new checkout button
}

// After the experiments, e.g. before </body>.
html.Append(visitor.RenderTrackingSnippet(cspNonce));
```

`TeamId` is your team's public id, a string of letters and digits. It is not the numeric id (`iid`) in the varify.js snippet.

## API

| Member                                         | Description                                                                                                         |
| ---------------------------------------------- | ------------------------------------------------------------------------------------------------------------------- |
| `new VarifyClient(options, httpClient, logger)` | One per application; thread-safe. `httpClient` and `logger` are optional                                            |
| `client.GetVisitorAsync(request)`              | Evaluates every experiment for this request's visitor. Never throws because of Varify                               |
| `visitor.GetAssignment(experimentId)`          | The visitor's `Assignment`; records the exposure. An unknown experiment returns the original, untracked              |
| `assignment.Is(variationId)`                   | Whether the visitor sees this variation                                                                             |
| `assignment.IsOriginal`                        | Whether the visitor sees the original                                                                               |
| `assignment.Source`                            | `Forced`, `Stored`, `Hash` or `Fallback`, for debugging                                                             |
| `visitor.RenderTrackingSnippet(nonce)`         | A `<script>` reporting each read experiment to varify.js once, first variation read wins. Empty when nothing to track |
| `visitor.Id`                                   | The id Varify buckets this visitor by, to store next to your own user id. `null` for bots                           |
| `visitor.NeedsCookieWrite`, `CookieValue`      | Whether to write the cookie, and its value                                                                          |
| `visitor.HasReadAssignments`                   | Whether `GetAssignment` was called; a response rendered after that must not be stored by a shared cache              |
| `VarifyVisitor.Untracked()`                    | A visitor without an id who sees the original and tracks nothing, for a request the SDK didn't evaluate             |

## Options

| Property          | Default                                       | Description                                                                                       |
| ----------------- | --------------------------------------------- | ------------------------------------------------------------------------------------------------- |
| `TeamId`          | required, unless `ConfigUrl` is set           | Your team's public id                                                                             |
| `ConfigUrl`       | `https://delivery.varify.io/ss/{TeamId}.json` | Your own mirror of the config. Serve it unchanged and keep it fresh                               |
| `Timeout`         | 300 ms                                        | How long a request waits for the config while none has loaded yet                                 |
| `RefreshInterval` | 60 s                                          | How old the config may get before the next request triggers a background refresh                 |

Without an `HttpClient`, the client creates and disposes its own. On .NET 10 it renews its connections every few minutes. On the `netstandard2.0` build, which .NET Framework and .NET 8 and 9 apps get, it keeps them, and with them the resolved DNS address, until the app restarts; pass an `HttpClient` from `IHttpClientFactory` there. Failed loads are logged as warnings with the event names `Timeout`, `Network`, `Http` and `InvalidConfig`.

## Behaviour to know

- **The config lives in memory.** Only the first request after startup waits for it, at most `Timeout`. After that, a stale config is served immediately while one background load refreshes it, so Varify never adds latency to a page.
- **Failure.** A failed refresh keeps the last good config. Without one, every experiment shows the original and nothing is tracked, while stored assignments are kept; the next attempt follows a few seconds later. Your pages never break because of Varify.
- **Sticky assignments.** A visitor keeps their variation for as long as the cookie lasts, even if the traffic split changes later. Bucketing is deterministic and identical to the JavaScript and PHP SDKs, so they can share the cookie.
- **Bots** get no id and always see the original.

## Previewing a variation

Add `?varify-force={experimentId}-{variationId}` to any URL, for example `?varify-force=269-311`. Variation `0` forces the original. The forced variation is stored in the cookie, so it sticks for later pages, and it is tracked like any other assignment.
