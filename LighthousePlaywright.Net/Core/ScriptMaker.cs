using LighthousePlaywright.Net.Objects;

using System.IO;
using System.Linq;

namespace LighthousePlaywright.Net.Core;

internal sealed class ScriptMaker(Options options)
{
    internal string TempFileName { get; private set; }

    internal string Produce(AuditRequest request, string nodeModulesPath)
    {
        if (request == null)
        {
            return null;
        }

        var data = GetTemplate;

        var jsOptions = new LighthouseJsOptions
        {
            ChromeFlags =
            [
                "--show-paint-rects",
                "--headless",
                "--no-sandbox"
            ],
            MaxWaitForLoad = request.MaxWaitForLoad,
            BlockedUrlPatterns = request.BlockedUrlPatterns,
            // Lighthouse would clear the cookies of the storage state before the audit
            DisableStorageReset = request.DisableStorageReset ?? (string.IsNullOrEmpty(request.StorageState) ? null : true),
            DisableDeviceEmulation = request.DisableDeviceEmulation,
            OnlyCategories = request.OnlyCategories,
            Preset = request.EmulatedFormFactor?.ToString().ToLower()
        };

        var optionsAsJson = JsonConvert.SerializeObject(jsOptions,
            Formatting.None,
            new JsonSerializerSettings
            {
                NullValueHandling = NullValueHandling.Ignore
            });

        var reportsAsJson = JsonConvert.SerializeObject(options.Reports,
            Formatting.None,
            new JsonSerializerSettings
            {
                NullValueHandling = NullValueHandling.Ignore
            });

        var thresholdsAsJson = JsonConvert.SerializeObject(options.Thresholds,
            Formatting.None,
            new JsonSerializerSettings
            {
                NullValueHandling = NullValueHandling.Ignore
            });

        data = data.Replace("{OPTIONS}", optionsAsJson).Replace("{REPORTS}", reportsAsJson)
            .Replace("{THRESHOLDS}", thresholdsAsJson)
            .Replace("{URL}", JsonConvert.SerializeObject(request.Url))
            .Replace("{STORAGE_STATE}", JsonConvert.SerializeObject(string.IsNullOrEmpty(request.StorageState) ? null : Path.GetFullPath(request.StorageState))).Replace("{PORT}", options.Port.ToString())
            .Replace("{PLAYWRIGHT_LIGHTHOUSE}", ModulePathAsJson(nodeModulesPath, "playwright-lighthouse"))
            .Replace("{PLAYWRIGHT}", ModulePathAsJson(nodeModulesPath, "playwright"));

        return data;
    }

    /// <summary>
    /// Builds the OS-specific path of a global module, encoded as a JS string literal.
    /// </summary>
    private static string ModulePathAsJson(string nodeModulesPath, string module)
    {
        return JsonConvert.SerializeObject(Path.Combine(nodeModulesPath, module));
    }

    public bool Save(string content)
    {
        this.TempFileName = null;

        var tempPath = Directory.CreateTempSubdirectory().FullName;

        var fullPath = Path.Combine(tempPath, $"lighthouse-net-{Guid.NewGuid():N}.js");
        try
        {
            File.WriteAllText(fullPath, content);
            this.TempFileName = fullPath;
            return true;
        }
        catch (Exception)
        {
            return false;
        }
    }

    public bool Delete()
    {
        if (string.IsNullOrEmpty(this.TempFileName))
        {
            return false;
        }

        try
        {
            File.Delete(this.TempFileName);

            // Save() creates a dedicated temp subdirectory per script, so remove it as well.
            var directory = Path.GetDirectoryName(this.TempFileName);
            if (!string.IsNullOrEmpty(directory) && Directory.Exists(directory) &&
                !Directory.EnumerateFileSystemEntries(directory).Any())
            {
                Directory.Delete(directory);
            }

            return true;
        }
        catch (Exception)
        {
            // ignore
        }

        return false;
    }

    private const string GetTemplate =
         """

         const { playAudit } = require({PLAYWRIGHT_LIGHTHOUSE});
         const playwright = require({PLAYWRIGHT});
         const fs = require('fs');
         const os = require('os');
         const path = require('path');

         async function openBrowser(storageState) {
             const args = ['--remote-debugging-port={PORT}'];

             if (!storageState) {
                 const browser = await playwright['chromium'].launch({ args });

                 return { page: await browser.newPage(), close: () => browser.close() };
             }

             // Lighthouse opens its own tab in the default browser context, the cookies must be
             // in that context, which is the persistent context (browser.newPage() creates a new one)
             const userDataDir = fs.mkdtempSync(path.join(os.tmpdir(), 'lighthouse-net-'));
             // viewport: null, otherwise playwright emulates its default viewport (1280x720) in every tab of the
             // context, also in the tab of lighthouse, and that conflicts with the emulation of lighthouse
             const context = await playwright['chromium'].launchPersistentContext(userDataDir, { args, viewport: null });
             const close = async () => {
                 await context.close();
                 fs.rmSync(userDataDir, { recursive: true, force: true });
             };

             try {
                 const state = JSON.parse(fs.readFileSync(storageState, 'utf8'));

                 if (state.cookies && state.cookies.length > 0) {
                     await context.addCookies(state.cookies);
                 }

                 return { page: context.pages()[0] || await context.newPage(), close };
             } catch (err) {
                 await close();
                 throw err;
             }
         }

         async function launchChromeAndRunLighthouse(url, opts, storageState) {
             const browser = await openBrowser(storageState);

             try {
                 await browser.page.goto(url);

                 const results = await playAudit({
                     page: browser.page,
                     opts: opts,
                     thresholds: {THRESHOLDS},
                     reports: {REPORTS},
                     port: {PORT},
                     ignoreError: true
                 });

                 // a page that could not be audited (e.g. the server answered with an error status code) has empty
                 // scores, then the runtime error of the report is the result, not the thresholds that are not matching
                 if (results.comparisonError && !results.lhr.runtimeError) {
                     throw new Error(results.comparisonError);
                 }

                 return results.lhr;
             } finally {
                 await browser.close();
             }
         }

         const opts = {OPTIONS};

         launchChromeAndRunLighthouse({URL}, opts, {STORAGE_STATE}).then(results => {
             console.log(JSON.stringify(results));
         }).catch(err => {
             console.error(err);
             process.exit(1);
         });
         """;
}