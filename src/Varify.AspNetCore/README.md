# Varify.AspNetCore

Server-side A/B testing with Varify for ASP.NET Core (.NET 10+): middleware, dependency injection and Razor tag helpers on top of [`Varify`](https://www.nuget.org/packages/Varify). The server decides which variation a visitor sees and renders it directly, so there is no flicker.

## Requirements

- ASP.NET Core on .NET 10 or later
- An experiment of type **server-side** in Varify
- varify.js on the page, if exposures should be tracked. The SDK hands every exposure to varify.js, which applies consent and sends it to your tracking provider.

## Install

```sh
dotnet add package Varify.AspNetCore
```

## Setup

```csharp
using Varify.AspNetCore;

builder.Services.AddVarify(options => options.TeamId = "your-team-id");

var app = builder.Build();
app.UseStaticFiles();
app.UseVarify();
app.MapRazorPages();
```

`TeamId` is your team's public id, a string of letters and digits. It is not the numeric id (`iid`) in the varify.js snippet. To keep it in `appsettings.json`, bind the section instead: `builder.Services.Configure<VarifyOptions>(builder.Configuration.GetSection("Varify"))`, then `AddVarify()` without arguments.

`UseVarify()` gives every request that reaches it a visitor id and their assignments, and writes the `varify` cookie when they change. Put it after static files and before your pages. Requests that don't pass it, such as paths excluded with `app.UseWhen(...)`, see the original and track nothing; so does anything that reads the visitor before `UseVarify()` runs, such as earlier middleware. With missing or invalid options, `UseVarify()` throws at startup.

## Razor

Register the tag helpers in `_ViewImports.cshtml`:

```cshtml
@addTagHelper *, Varify.AspNetCore
```

Render a variation with `<varify-experiment>`. It renders its content only when the visitor sees that variation, without a wrapping element, and counts as an exposure either way:

```cshtml
<varify-experiment id="269" variation="311">
    <partial name="_NewCheckoutButton" />
</varify-experiment>
<varify-experiment id="269" original>
    <partial name="_CheckoutButton" />
</varify-experiment>
```

Report the exposures with `<varify-tracking>`, last in your layout's `<body>`, after `RenderBody()` and every `RenderSection()`. An experiment rendered after it isn't tracked:

```cshtml
<body>
    @RenderBody()
    <varify-tracking nonce="@cspNonce" />
</body>
```

`nonce` is optional; pass your Content-Security-Policy nonce if the page uses one.

## Code

The request's `VarifyVisitor` is a scoped service, and `HttpContext.GetVarifyVisitor()` returns the same instance:

```csharp
app.MapGet("/checkout", (VarifyVisitor visitor) =>
    visitor.GetAssignment(269).Is(311) ? NewCheckout() : Checkout());
```

```cshtml
@inject Varify.VarifyVisitor Visitor
@if (Visitor.GetAssignment(269).Is(311)) { … }
```

Every read of an assignment counts as an exposure. The [`Varify` README](https://www.nuget.org/packages/Varify) describes `VarifyVisitor` and `Assignment`.

## Options

`VarifyOptions` (`TeamId`, `ConfigUrl`, `Timeout`, `RefreshInterval`) are described in the [`Varify` README](https://www.nuget.org/packages/Varify). The cookie is configured with `VarifyCookieOptions`:

```csharp
builder.Services.Configure<VarifyCookieOptions>(cookie => cookie.Domain = ".example.com");
```

| Property   | Default    | Description                                                                 |
| ---------- | ---------- | --------------------------------------------------------------------------- |
| `Name`     | `varify`   | The cookie's name                                                           |
| `Domain`   | none       | `.example.com` shares assignments across subdomains                         |
| `MaxAge`   | 400 days   | How long the cookie lives; 400 days is the most browsers accept             |
| `SameSite` | `Lax`      | The cookie's SameSite mode                                                  |
| `IsEssential` | `false` | Whether the cookie is written without consent when your cookie policy asks for it |

The cookie is always `HttpOnly` with path `/`, and `Secure` on HTTPS requests. The JavaScript and PHP SDKs read the same cookie.

### Cookie consent

The cookie follows ASP.NET Core's [cookie consent](https://learn.microsoft.com/aspnet/core/security/gdpr): with `CookiePolicyOptions.CheckConsentNeeded` set, it is only written once the visitor has consented. Until then, every request is a new visitor, who is assigned again and may see a different variation from page to page. Set `IsEssential = true` to write it regardless; whether that is allowed for your site is yours to decide.

## Caching

A response whose page read an assignment, or that writes the cookie, is sent with `Cache-Control: private, no-store, max-age=0`, whatever the app set: a shared cache such as a CDN would hand this visitor's variations to everyone, and drop the cookie that assigns a new visitor. Pages without experiments keep the app's own caching. An assignment read after the response has started, e.g. while streaming, comes too late to change the header.

Don't use output caching or response caching on pages that render experiments: they cache inside the app, where `Cache-Control` doesn't reach.

## Previewing a variation

Add `?varify-force={experimentId}-{variationId}` to any URL, for example `?varify-force=269-311`. Variation `0` forces the original. The forced variation is stored in the cookie, so it sticks for later pages.
