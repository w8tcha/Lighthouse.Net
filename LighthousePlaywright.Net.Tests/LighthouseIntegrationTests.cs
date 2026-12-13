using AwesomeAssertions;

using LighthousePlaywright.Net.Objects;

using System;
using System.Net;
using System.Net.Sockets;
using System.Threading.Tasks;

using NUnit.Framework;

namespace LighthousePlaywright.Net.Tests;

[NUnit.Framework.Category("Integration")]
public class LighthouseIntegrationTests
{
    [Test]
    public async Task LighthouseTest()
    {
        var lh = new Lighthouse();
        var res = await lh.RunAsync("http://example.com");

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

    [Test]
    public async Task OnlyCategoriesTest()
    {
        var lh = new Lighthouse();
        var ar = new AuditRequest("http://example.com")
        {
            OnlyCategories =
            [
                Category.Performance
            ],
            EnableLogging = true
        };
        var res = await lh.RunAsync(ar);

        res.Should().NotBeNull();
        res.Performance.Should().NotBeNull();
        (res.Performance > 0.5m).Should().BeTrue();
        res.Accessibility.Should().BeNull();
    }

    [Test]
    public async Task ScreenShots()
    {
        var lh = new Lighthouse();
        var res = await lh.RunAsync("http://example.com");

        res.Should().NotBeNull();
        res.FinalScreenshot.Should().NotBeNull();
        string.IsNullOrWhiteSpace(res.FinalScreenshot.Base64Data).Should().BeFalse();

        res.Thumbnails.Should().NotBeNull();
        (res.Thumbnails.Count == 0).Should().BeFalse();
        string.IsNullOrWhiteSpace(res.Thumbnails[0].Base64Data).Should().BeFalse();
    }

    [Test]
    public async Task FormFactorTest()
    {
        var lh = new Lighthouse();
        var ar = new AuditRequest("http://example.com")
        {
            EmulatedFormFactor = AuditRequest.FormFactor.Desktop
        };

        var res = await lh.RunAsync(ar);

        res.Should().NotBeNull();
    }

    [Test]
    public async Task ServerErrorPage_ReturnsRuntimeError()
    {
        // a local server that answers every request with 500
        var port = GetFreePort();
        using var listener = new HttpListener();
        listener.Prefixes.Add($"http://localhost:{port}/");
        listener.Start();

        var server = Task.Run(async () =>
        {
            while (listener.IsListening)
            {
                HttpListenerContext context;

                try
                {
                    context = await listener.GetContextAsync();
                }
                catch (HttpListenerException)
                {
                    return;
                }
                catch (ObjectDisposedException)
                {
                    return;
                }

                context.Response.StatusCode = 500;
                context.Response.Close();
            }
        });

        try
        {
            var res = await new Lighthouse().RunAsync($"http://localhost:{port}/");

            res.Should().NotBeNull();
            res.RuntimeError.Should().NotBeNull();
            res.RuntimeError.Code.Should().Be("ERRORED_DOCUMENT_REQUEST");
            res.RuntimeError.Message.Should().Contain("Status code: 500");
            res.Performance.Should().BeNull();
        }
        finally
        {
            listener.Stop();
            await server;
        }
    }

    [Test]
    public async Task ThresholdNotMatching_Throws()
    {
        var lh = new Lighthouse(new Options
        {
            Thresholds = new Thresholds
            {
                Performance = 101
            }
        });

        var act = () => lh.RunAsync("http://example.com");

        await act.Should().ThrowAsync<Exception>().WithMessage("*threshold*");
    }

    private static int GetFreePort()
    {
        var tcpListener = new TcpListener(IPAddress.Loopback, 0);
        tcpListener.Start();
        var port = ((IPEndPoint)tcpListener.LocalEndpoint).Port;
        tcpListener.Stop();
        return port;
    }
}