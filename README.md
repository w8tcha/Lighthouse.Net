# LighthousePlaywright.Net
<br>
  <p align="center">
      <img src="https://github.com/w8tcha/Lighthouse.Net/raw/refs/heads/master/lighthouse-logo.svg" alt="logo">
  <p align="center">
    Auditing, performance metrics, and best practices for Progressive Web Apps in .NET tests.
  </p>
<br>

[![Nuget](https://img.shields.io/nuget/v/LighthousePlaywright.Net.svg)](https://www.nuget.org/packages/LighthousePlaywright.Net)
[![Build](https://github.com/w8tcha/Lighthouse.Net/actions/workflows/build.yml/badge.svg)](https://github.com/w8tcha/Lighthouse.Net/actions/workflows/build.yml)
[![Coverage](https://github.com/w8tcha/Lighthouse.Net/raw/badges/badge_linecoverage.svg)](https://github.com/w8tcha/Lighthouse.Net/actions/workflows/build.yml)
[![Ko-fi](https://img.shields.io/badge/Ko--fi-Support%20Me-ff5e5b?logo=ko-fi&logoColor=white)](https://ko-fi.com/w8tcha)

This is a .NET (c#) library for [Google Lighthouse](https://github.com/GoogleChrome/lighthouse) tool.

[Lighthouse](https://developers.google.com/web/tools/lighthouse) is a tool developed by Google that analyzes web apps and web pages, collecting modern performance metrics and insights on developer best practices.

[Playwright](https://www.npmjs.com/package/playwright) is a Node library to automate Chromium, Firefox and WebKit with a single API. Playwright is built to enable cross-browser web automation that is ever-green, capable, reliable and fast.

> [!NOTE]  
> Project based on https://github.com/dima-horror/lighthouse.net but instead of the need for an installed version of chrome it uses playwright.

### How to install

You need to install lighthouse and playwright-lighthouse as Node module on machine ([more info](https://developers.google.com/web/tools/lighthouse/)).

2. Install the current version of [Node](https://nodejs.org/).
3. Install Lighthouse and playwright-lighthouse. The `-g` flag installs it as a global modules.

``` cmd
> npm install -g lighthouse playwright playwright-lighthouse
```

4. Install lighthouse.net into your project via NuGet
``` cmd
PM> Install-Package LighthousePlaywright.Net
```

### Basic example

```csharp
public class LighthouseTest
{
    [Fact]
    public async Task ExampleComAudit()
    {
        var lh = new Lighthouse();
        var res = await lh.Run("http://example.com");
		
        res.Should().NotBeNull();
        res.Performance.Should().NotBeNull();
        (res.Performance > 0.5m).Should().BeTrue();

        res.Accessibility.Should().NotBeNull();
        (res.Accessibility > 0.5m).Should().BeTrue();

        res.BestPractices.Should().NotBeNull();
        (res.BestPractices > 0.5m).Should().BeTrue();

        res.Seo.Should().NotBeNull();
        (res.Seo > 0.2m).Should().BeTrue();
    }
}
```

## Options
You can parse options to the lighthouse constructor..

```csharp
 var options = new Options
 {
     Port = 9222
 };

 var lh = new Lighthouse(options);
```

### Port
The Chrome Port - **Default:** a free port chosen automatically at construction time, so that concurrent audits don't collide on the same port. Set it explicitly if you need a fixed port.

### Thresholds
```csharp
 var options = new Options
{
    Thresholds = new Thresholds
    {
        Performance = 50, 
        Accessibility = 50, 
        BestPractices = 50, 
        Seo = 50
    }
};

 var lh = new Lighthouse(options);
```
Note: `Pwa` is left unset by default, since recent versions of Lighthouse removed the `pwa` category — setting it will make the audit fail unless you also pass `OnlyCategories` explicitly including `pwa` on a Lighthouse version that still supports it.

If you don't provide any threshold argument to the playAudit command, the test will fail if at least one of your metrics is under 50.

### Pages that could not be audited
When Lighthouse could not audit the page, e.g. because the server answered with an error status code, the thresholds are not checked and `RunAsync` returns a result with `RuntimeError` set (all scores are `null`):

```csharp
var res = await new Lighthouse().RunAsync("https://localhost:5001/");

if (res.RuntimeError is not null)
{
    // e.g. ERRORED_DOCUMENT_REQUEST: Lighthouse was unable to reliably load the page you requested. ... (Status code: 500)
    Assert.Fail(res.RuntimeError.ToString());
}
```

### Reports
This library can produce Lighthouse CSV, HTML and JSON audit reports. These reports can be useful for ongoing audits and monitoring from build to build.

```csharp
 var options = new Options
{
    Reports = new Reports
    {
        Formats = new Formats
        {
            Json = true, //defaults to false
            Html = true, //defaults to false
            Csv = true //defaults to false
        },
        Name = "name-of-the-report", // defaults to $"lighthouse-{DateTimeOffset.UtcNow.ToUnixTimeMilliseconds()}"
        Directory = "path/to/directory" // defaults to '../lighthouse'
    }
};

 var lh = new Lighthouse(options);
```
### Audit as a logged-in user
Log in with Playwright, save the storage state of the browser context and pass the file with the `AuditRequest`. The cookies of the file are added to the browser before the audit.

```csharp
await context.StorageStateAsync(new BrowserContextStorageStateOptions { Path = "state.json" });

var res = await new Lighthouse().RunAsync(new AuditRequest("https://localhost:5001/account")
{
    StorageState = "state.json"
});
```
Lighthouse clears the cookies of the audited origin before an audit, so `DisableStorageReset` defaults to `true` when a storage state is set.
